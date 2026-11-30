using Application.Common;
using Application.Features.Floorball.Tournaments.Commands;
using Application.Features.Floorball.Tournaments.DTOs;
using Application.Features.Floorball.Tournaments.Handlers;
using Domain.Entities.Common;
using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Common;
using Domain.Enums.Floorball;
using Domain.Repositories.Floorball;
using Domain.ValueObjects.Floorball;
using Microsoft.Extensions.Logging;
using Moq;

namespace ApplicationTestProject.Handlers.Floorball;

/// <summary>
/// Bracket generation for formats outside 2/4/8: one group of three, and manual playoffs.
/// </summary>
public class FloorballTournamentPlayoffGenerationTests
{
    private readonly Mock<IFloorballTournamentRepository> _tournamentRepo = new();
    private readonly Mock<IFloorballMatchRepository> _matchRepo = new();
    private readonly Mock<IFloorballTeamRepository> _teamRepo = new();
    private readonly Mock<IFloorballUnitOfWork> _unitOfWork = new();
    private readonly List<FloorballMatch> _added = new();

    [Fact]
    public async Task Handle_OneGroupOfThreeAllAdvancing_CreatesSemifinalAndFinalWithBye()
    {
        (FloorballTournament tournament, List<FloorballTeam> teams, List<FloorballMatch> groupMatches) = CreateOneGroupOfThree();
        StartTournamentPlayoffStageHandler handler = CreateHandler(tournament, teams, groupMatches);

        Result<FloorballTournamentDto> result = await handler.Handle(
            new StartFloorballTournamentPlayoffStageCommand(tournament.Id),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue(result.Error);
        tournament.TournamentStatus.Should().Be(FloorballTournamentStatus.PlayoffStage);
        _added.Should().HaveCount(2);
        FloorballMatch semifinal = _added.Single(m => m.PlayoffRound == FloorballPlayoffRound.SemiFinal);
        FloorballMatch final = _added.Single(m => m.PlayoffRound == FloorballPlayoffRound.Final);
        semifinal.HomeTeamId.Should().Be(teams[1].Id);
        semifinal.AwayTeamId.Should().Be(teams[2].Id);
        semifinal.NextMatchId.Should().Be(final.Id);
        semifinal.NextMatchSlot.Should().Be(FloorballPlayoffSlot.Away);
        final.HomeTeamId.Should().Be(teams[0].Id, "the group winner has a bye into the final");
    }

    [Fact]
    public async Task Handle_GenerateBracketFalse_OnlyStartsPlayoffStage()
    {
        (FloorballTournament tournament, List<FloorballTeam> teams, List<FloorballMatch> groupMatches) = CreateOneGroupOfThree();
        StartTournamentPlayoffStageHandler handler = CreateHandler(tournament, teams, groupMatches);

        Result<FloorballTournamentDto> result = await handler.Handle(
            new StartFloorballTournamentPlayoffStageCommand(tournament.Id, GenerateBracket: false),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        tournament.TournamentStatus.Should().Be(FloorballTournamentStatus.PlayoffStage);
        _added.Should().BeEmpty();
    }

    private StartTournamentPlayoffStageHandler CreateHandler(
        FloorballTournament tournament,
        List<FloorballTeam> teams,
        List<FloorballMatch> matches)
    {
        _tournamentRepo
            .Setup(r => r.GetByIdWithGroupsAsync(tournament.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tournament);
        _matchRepo
            .Setup(r => r.GetByCompetitionIdAsync(tournament.Id))
            .ReturnsAsync(matches);
        _matchRepo
            .Setup(r => r.AddAsync(It.IsAny<FloorballMatch>()))
            .Callback<FloorballMatch>(m => _added.Add(m))
            .Returns(Task.CompletedTask);
        _teamRepo
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid?>(), It.IsAny<Guid?>()))
            .ReturnsAsync((Guid? id, Guid? _) => teams.FirstOrDefault(t => t.Id == id));

        return new StartTournamentPlayoffStageHandler(
            _tournamentRepo.Object,
            _matchRepo.Object,
            _teamRepo.Object,
            _unitOfWork.Object,
            Mock.Of<ILogger<StartTournamentPlayoffStageHandler>>());
    }

    private static (FloorballTournament, List<FloorballTeam>, List<FloorballMatch>) CreateOneGroupOfThree()
    {
        FloorballTournament tournament = new(
            "Cup",
            new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 8, 2, 0, 0, 0, DateTimeKind.Utc),
            venue: "Arena");
        tournament.UpdateTournamentRules(new FloorballTournamentRules(
            FloorballMatchRules.Default(),
            FloorballMatchRules.Default(),
            teamsAdvancingPerGroup: 3,
            hasPlayoffStage: true,
            hasThirdPlaceMatch: true));

        List<FloorballTeam> teams = new()
        {
            CreateTeam("First"),
            CreateTeam("Second"),
            CreateTeam("Third")
        };
        FloorballTournamentGroup group = tournament.AddGroup("A");
        foreach (FloorballTeam team in teams)
        {
            group.AddTeam(team);
        }
        tournament.StartGroupStage();

        // First beats both, Second beats Third.
        List<FloorballMatch> matches = new()
        {
            GroupMatch(tournament, group, teams[0], teams[1], 3, 1),
            GroupMatch(tournament, group, teams[0], teams[2], 4, 0),
            GroupMatch(tournament, group, teams[1], teams[2], 2, 1)
        };
        return (tournament, teams, matches);
    }

    private static FloorballMatch GroupMatch(
        FloorballTournament tournament,
        FloorballTournamentGroup group,
        FloorballTeam home,
        FloorballTeam away,
        int homeGoals,
        int awayGoals)
    {
        FloorballMatch match = new(tournament, home, away, new DateTime(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc), "Arena");
        match.SetTournamentInfo(FloorballTournamentStage.GroupStage, group.Id);
        match.EnterFinalResult(homeGoals, awayGoals, MatchDecision.Regulation);
        return match;
    }

    private static FloorballTeam CreateTeam(string name)
    {
        Club club = new(name + " Club");
        return new FloorballTeam(
            name,
            divisionId: null,
            club,
            homeArena: "Arena",
            primaryJerseyColor: "Blue",
            teamCategory: TeamCategory.Adult);
    }
}
