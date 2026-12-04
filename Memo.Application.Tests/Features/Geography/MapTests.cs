using FluentAssertions;
using Memo.Application.Features.Geography.Commands.ImportMaps;
using Memo.Application.Features.Geography.Queries.GetMap;
using Memo.Application.Features.Geography.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;
using Memo.Domain.ValueObjects;
using NSubstitute;
using Xunit;

namespace Memo.Application.Tests.Features.Geography;

public sealed class MapTests
{
    [Fact]
    public async Task Import_UpdatesExistingMapsAndAddsTheNewOnes()
    {
        MapDrawing existing = new("33", "Antigo", Content(false));
        IMapSource source = Substitute.For<IMapSource>();
        source.DownloadAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            new SourceMap("33", "Rio de Janeiro", Content(false)),
            new SourceMap("3303302", "Niterói", Content(true)),
        });
        IMapDrawingRepository repository = Substitute.For<IMapDrawingRepository>();
        repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new[] { existing });
        IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();

        ImportMapsResponse result = await new ImportMapsCommandHandler(source, repository, unitOfWork)
            .HandleAsync(new ImportMapsCommand(), CancellationToken.None);

        result.Should().Be(new ImportMapsResponse(1, 1));
        existing.Name.Should().Be("Rio de Janeiro");
        repository.Received(1).Add(Arg.Is<MapDrawing>(drawing => drawing.Code == "3303302"));
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Get_FailsWhenTheMapWasNotImported()
    {
        GetMapQueryHandler handler = new(Substitute.For<IMapDrawingRepository>());

        Func<Task> act = () => handler.HandleAsync(new GetMapQuery("33"), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException<MapDrawing>>();
    }

    private static MapContent Content(bool hasNeighborhoods) =>
        new("0 0 10 10", [new MapShape("A", null, null, "M0 0L1 0L1 1Z", 0, 0)], [], [], hasNeighborhoods);
}
