using FluentValidation;
using Memo.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.Json;

namespace Memo.API.Exceptions;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = exception switch
        {
            ValidationException ex => CreateValidationProblem(ex),
            JsonException ex => CreateJsonValidationProblem(ex),
            DomainException ex => Create(422, "Violação de regra de negócio", ex.Message),
            ExternalServiceException ex => Create(503, "Serviço indisponível", ex.Message),
            DbUpdateConcurrencyException => Create(409, "Conflito", "O registro foi alterado por outra operação. Atualize a tela."),
            _ when IsUniqueViolation(exception) => Create(409, "Conflito", "Este registro já existe."),
            _ when IsEntityNotFound(exception) => Create(404, "Não encontrado", exception.Message),
            _ => null
        };

        if (problemDetails is null)
        {
            logger.LogError(exception, "Unhandled exception");
            problemDetails = Create(
                StatusCodes.Status500InternalServerError,
                "Erro interno do servidor",
                "Ocorreu um erro inesperado. Tente novamente mais tarde.");
        }
        else
        {
            logger.LogWarning("Request failed ({Status}): {Message}", problemDetails.Status, exception.Message);
        }

        problemDetails.Instance = httpContext.Request.Path;
        httpContext.Response.StatusCode = problemDetails.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
    
    static bool IsUniqueViolation(Exception ex) =>
        ex is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } };

    private static bool IsEntityNotFound(Exception exception) =>
        exception.GetType() is { IsGenericType: true } type &&
        type.GetGenericTypeDefinition() == typeof(EntityNotFoundException<>);

    private static ProblemDetails Create(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static ProblemDetails CreateValidationProblem(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToArray()
            );
        var problemDetails = Create(
            StatusCodes.Status400BadRequest,
            "Falha na solicitação",
            "Uma ou mais validações falharam.");
        problemDetails.Extensions["errors"] = errors;
        return problemDetails;
    }

    private static ProblemDetails CreateJsonValidationProblem(JsonException exception)
    {
        string? fieldName = exception.Path?
            .Split(new[] { '.', '[', ']' }, StringSplitOptions.RemoveEmptyEntries)
            .LastOrDefault(segment => segment != "$");
        var problemDetails = Create(
            StatusCodes.Status400BadRequest,
            "Falha na solicitação",
            "O corpo da solicitação contém um valor inválido.");
        problemDetails.Extensions["errors"] = new Dictionary<string, string[]>
        {
            [fieldName ?? "Request"] = ["O valor informado é inválido."]
        };
        return problemDetails;
    }
}
