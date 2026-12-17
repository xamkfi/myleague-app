using Application.Common;
using Application.Features.Common.CrossCutting.MatchTimer.Services;
using Application.Features.Floorball.Tournaments.Commands;
using Application.Features.Floorball.Tournaments.Handlers;
using Application.Features.Football.Tournaments.Commands;
using Application.Features.Football.Tournaments.Handlers;
using Application.Features.Hockey.Tournaments.Commands;
using Application.Features.Hockey.Tournaments.Handlers;
using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Teams;
using Domain.Entities.Football.Competitions;
using Domain.Entities.Football.Matches;
using Domain.Entities.Football.Teams;
using Domain.Entities.Hockey.Competitions;
using Domain.Entities.Hockey.Matches;
using Domain.Enums.Floorball;
using Domain.Enums.Football;
using Domain.Enums.Hockey.Matches;
using Domain.Repositories.Floorball;
using Domain.Repositories.Football;
using Domain.Repositories.Hockey;
using Domain.ValueObjects.Football;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ApplicationTestProject.Handlers.Deletion;

public class ForceDeleteTournamentHandlerTests
{
    private static readonly DateTime Start = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Floorball_Force_RemovesEverythingAndTakesBackCareerCredits()
    {
        FloorballTournament tournament = new("Test cup", Start, Start.AddDays(1));
        tournament.CancelTournament();
        FloorballPlayer player = new(Guid.NewGuid(), new Domain.ValueObjects.Floorball.Position(FloorballPosition.Forward));
        player.RecordGoal();
        player.RecordGoal();
        player.RecordAssist();
        FloorballMocks mocks = new(tournament, matches: []);
        mocks.Matches
            .Setup(r => r.GetCareerCreditsByCompetitionIdAsync(tournament.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Guid>)[player.Id], (IReadOnlyList<Guid>)[player.Id]));
        mocks.Players.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        Result result = await mocks.Handler.Handle(new DeleteFloorballTournamentCommand(tournament.Id, true), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, player.CareerGoals);
        Assert.Equal(0, player.CareerAssists);
        mocks.Matches.Verify(r => r.DeleteAllByCompetitionIdAsync(tournament.Id, It.IsAny<CancellationToken>()), Times.Once);
        mocks.Statistics.Verify(r => r.ResetCompetitionStatisticsAsync(tournament.Id, It.IsAny<CancellationToken>()), Times.Once);
        mocks.Tournaments.Verify(r => r.DeleteCompetitionRostersAsync(tournament.Id, It.IsAny<CancellationToken>()), Times.Once);
        mocks.Tournaments.Verify(r => r.DeleteAsync(tournament, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Football_Force_RemovesEverythingAndTakesBackCareerCredits()
    {
        FootballTournament tournament = new("Test cup", Start, Start.AddDays(1));
        tournament.CancelTournament();
        FootballPlayer player = new(Guid.NewGuid(), new FootballPositionPreference(FootballPosition.None));
        player.RecordGoal();

        Mock<IFootballTournamentRepository> tournaments = new();
        Mock<IFootballMatchRepository> matches = new();
        Mock<IFootballPlayerRepository> players = new();
        Mock<IFootballStatisticsRepository> statistics = new();
        Mock<IFootballUnitOfWork> unitOfWork = new();
        tournaments.Setup(r => r.GetByIdAsync(tournament.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tournament);
        matches.Setup(r => r.GetByCompetitionIdReadOnlyAsync(tournament.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FootballMatch>());
        matches.Setup(r => r.GetCareerCreditsByCompetitionIdAsync(tournament.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Guid>)[player.Id], (IReadOnlyList<Guid>)[]));
        players.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        unitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task> work, CancellationToken token) => work(token));
        DeleteFootballTournamentHandler handler = new(
            tournaments.Object, matches.Object, players.Object, statistics.Object,
            Mock.Of<IMatchTimerService>(), unitOfWork.Object, Mock.Of<ILogger<DeleteFootballTournamentHandler>>());

        Result result = await handler.Handle(new DeleteFootballTournamentCommand(tournament.Id, true), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, player.CareerGoals);
        matches.Verify(r => r.DeleteAllByCompetitionIdAsync(tournament.Id, It.IsAny<CancellationToken>()), Times.Once);
        statistics.Verify(r => r.ResetCompetitionStatisticsAsync(tournament.Id, It.IsAny<CancellationToken>()), Times.Once);
        tournaments.Verify(r => r.DeleteAsync(tournament, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hockey_TournamentWithMatches_IsDeletedOnlyWhenForced(bool force)
    {
        HockeyTournament tournament = new("Test cup", Start, Start.AddDays(1));
        tournament.Cancel();
        HockeyMatch match = new(Start, HockeyMatchType.TournamentPlayoff, competitionId: tournament.Id);

        Mock<IHockeyCompetitionRepository> competitions = new();
        Mock<IHockeyMatchRepository> matches = new();
        Mock<IHockeyStatisticsRepository> statistics = new();
        Mock<IHockeyUnitOfWork> unitOfWork = new();
        competitions.Setup(r => r.GetTournamentByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        matches.Setup(r => r.GetByCompetitionIdAsync(tournament.Id)).ReturnsAsync(new List<HockeyMatch> { match });
        unitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task> work, CancellationToken token) => work(token));
        DeleteHockeyTournamentHandler handler = new(
            competitions.Object, matches.Object, statistics.Object,
            Mock.Of<IMatchTimerService>(), unitOfWork.Object, Mock.Of<ILogger<DeleteHockeyTournamentHandler>>());

        Result result = await handler.Handle(new DeleteHockeyTournamentCommand(tournament.Id, force), CancellationToken.None);

        Assert.Equal(force, result.IsSuccess);
        competitions.Verify(r => r.DeleteAsync(tournament.Id, It.IsAny<CancellationToken>()), force ? Times.Once() : Times.Never());
        matches.Verify(r => r.DeleteAllByCompetitionIdAsync(tournament.Id, It.IsAny<CancellationToken>()), force ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Hockey_WithoutForce_DeletesMatchesOnlyForUnstartedDraft(bool started, bool deleted)
    {
        HockeyTournament tournament = new("Test cup", Start, Start.AddDays(1));
        if (started)
        {
            tournament.AdvanceToGroupStage();
        }

        HockeyMatch match = new(Start, HockeyMatchType.TournamentPlayoff, competitionId: tournament.Id);

        Mock<IHockeyCompetitionRepository> competitions = new();
        Mock<IHockeyMatchRepository> matches = new();
        Mock<IHockeyUnitOfWork> unitOfWork = new();
        competitions.Setup(r => r.GetTournamentByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        matches.Setup(r => r.GetByCompetitionIdAsync(tournament.Id)).ReturnsAsync(new List<HockeyMatch> { match });
        unitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task> work, CancellationToken token) => work(token));
        DeleteHockeyTournamentHandler handler = new(
            competitions.Object, matches.Object, Mock.Of<IHockeyStatisticsRepository>(),
            Mock.Of<IMatchTimerService>(), unitOfWork.Object, Mock.Of<ILogger<DeleteHockeyTournamentHandler>>());

        Result result = await handler.Handle(new DeleteHockeyTournamentCommand(tournament.Id), CancellationToken.None);

        Assert.Equal(deleted, result.IsSuccess);
        competitions.Verify(r => r.DeleteAsync(tournament.Id, It.IsAny<CancellationToken>()), deleted ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task Floorball_WithoutForce_RefusesTournamentWithMatches()
    {
        FloorballTournament tournament = new("Test cup", Start, Start.AddDays(1));
        tournament.CancelTournament();
        FloorballMocks mocks = new(tournament, matches: []);
        mocks.Matches
            .Setup(r => r.GetCountAsync(
                It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(),
                It.IsAny<FloorballMatchStatus?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        Result result = await mocks.Handler.Handle(new DeleteFloorballTournamentCommand(tournament.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        mocks.Tournaments.Verify(r => r.DeleteAsync(It.IsAny<FloorballTournament>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class FloorballMocks
    {
        public Mock<IFloorballTournamentRepository> Tournaments { get; } = new();
        public Mock<IFloorballMatchRepository> Matches { get; } = new();
        public Mock<IFloorballPlayerRepository> Players { get; } = new();
        public Mock<IFloorballStatisticsRepository> Statistics { get; } = new();
        public DeleteFloorballTournamentHandler Handler { get; }

        public FloorballMocks(FloorballTournament tournament, List<FloorballMatch> matches)
        {
            Mock<IFloorballUnitOfWork> unitOfWork = new();
            unitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task> work, CancellationToken token) => work(token));
            Tournaments.Setup(r => r.GetByIdAsync(tournament.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tournament);
            Matches.Setup(r => r.GetByCompetitionIdReadOnlyAsync(tournament.Id, It.IsAny<CancellationToken>())).ReturnsAsync(matches);
            Handler = new DeleteFloorballTournamentHandler(
                Tournaments.Object, Matches.Object, Players.Object, Statistics.Object,
                Mock.Of<IMatchTimerService>(), unitOfWork.Object, Mock.Of<ILogger<DeleteFloorballTournamentHandler>>());
        }
    }
}
