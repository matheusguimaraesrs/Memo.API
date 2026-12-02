using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Memo.API.Exceptions;
using Memo.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Memo.API.Tests.Exceptions;

public sealed class GlobalExceptionHandlerTests
{
    private readonly GlobalExceptionHandler _handler =
        new(NullLogger<GlobalExceptionHandler>.Instance);

    [Fact]
    public async Task TryHandleAsync_Should_Return_BadRequest_For_ValidationException()
    {
        var exception = new ValidationException(
            [new ValidationFailure("Name", "Nome é obrigatório.")]);

        var response = await HandleAsync(exception);

        response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        response.Body.Should().Contain("\"title\":\"Falha na solicitação\"");
        response.Body.Should().Contain("\"Name\":[\"Nome é obrigatório.\"]");
    }

    [Fact]
    public async Task TryHandleAsync_Should_Return_FieldValidation_For_InvalidJsonValue()
    {
        var exception = new JsonException("Invalid value.", "$.companyId", null, null);

        var response = await HandleAsync(exception);

        response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        response.Body.Should().Contain("\"title\":\"Falha na solicitação\"");
        response.Body.Should().Contain("\"companyId\":[\"O valor informado é inválido.\"]");
    }

    [Fact]
    public async Task TryHandleAsync_Should_Return_UnprocessableEntity_For_DomainException()
    {
        var exception = new DomainException("Vendedor inválido.");

        var response = await HandleAsync(exception);

        response.StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);
        response.Body.Should().Contain("\"title\":\"Violação de regra de negócio\"");
        response.Body.Should().Contain("\"detail\":\"Vendedor inválido.\"");
    }

    [Fact]
    public async Task TryHandleAsync_Should_Return_NotFound_For_EntityNotFoundException()
    {
        var exception = new EntityNotFoundException<TestEntity>();

        var response = await HandleAsync(exception);

        response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        response.Body.Should().Contain("\"title\":\"Não encontrado\"");
        response.Body.Should().Contain("\"detail\":\"O registro solicitado não foi encontrado.\"");
    }

    [Fact]
    public async Task TryHandleAsync_Should_Return_InternalServerError_For_UnexpectedException()
    {
        var response = await HandleAsync(new InvalidOperationException("Falha inesperada."));

        response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        response.Body.Should().Contain("\"title\":\"Erro interno do servidor\"");
        response.Body.Should().Contain(
            "\"detail\":\"Ocorreu um erro inesperado. Tente novamente mais tarde.\"");
    }

    private async Task<(int StatusCode, string Body)> HandleAsync(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/sellers";
        context.Response.Body = new MemoryStream();
        await _handler.TryHandleAsync(context, exception, CancellationToken.None);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        return (context.Response.StatusCode, await reader.ReadToEndAsync());
    }

    private sealed class TestEntity
    {
    }
}
