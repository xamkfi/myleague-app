using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Common;
using Domain.Enums.Floorball;

namespace DomainTestProject.Floorball;

/// <summary>
/// Result-only entry, relaxed tournament start requirements and placement games.
/// </summary>
public class FloorballMatchFinalResultTests
{
    [Fact]
    public void EnterFinalResult_ScheduledMatchWithoutLineup_CompletesWithScore()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateSeason());

        match.EnterFinalResult(4, 2, MatchDecision.Regulation);

        match.Status.Should().Be(FloorballMatchStatus.Completed);
        match.HomeScore.Should().Be(4);
        match.AwayScore.Should().Be(2);
        match.IsResultOnly.Should().BeTrue();
        match.WentToOvertime.Should().BeFalse();
    }

    [Fact]
    public void EnterFinalResult_Overtime_AddsOvertimePeriodWithDecidingGoal()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateSeason());

        match.EnterFinalResult(2, 3, MatchDecision.Overtime);

        match.WentToOvertime.Should().BeTrue();
        FloorballPeriodScore overtime = match.PeriodScores.Single(ps => ps.PeriodNumber == match.OvertimePeriodNumber);
        overtime.AwayScore.Should().Be(1);
        overtime.HomeScore.Should().Be(0);
    }

    [Fact]
    public void EnterFinalResult_OvertimeWithTwoGoalMargin_Throws()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateSeason());

        Action act = () => match.EnterFinalResult(4, 2, MatchDecision.Overtime);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void EnterFinalResult_PlayoffDraw_Throws()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateTournament());
        match.SetPlayoffInfo(FloorballPlayoffRound.PlacementGame, 0, null, null, placementPosition: 5);

        Action act = () => match.EnterFinalResult(1, 1, MatchDecision.Regulation);

        act.Should().Throw<InvalidOperationException>().WithMessage("*draw*");
    }

    [Fact]
    public void EnterFinalResult_MatchWithGoalEvents_Throws()
    {
        FloorballTestHelpers.ReadyFloorballMatch ready = FloorballTestHelpers.CreateReadyMatch();
        ready.Match.Start();
        ready.Match.RecordGoal(ready.Home, ready.HomePlayers[1], null, null, 1, 60);

        Action act = () => ready.Match.EnterFinalResult(1, 0, MatchDecision.Regulation);

        act.Should().Throw<InvalidOperationException>().WithMessage("*events*");
    }

    [Fact]
    public void ReopenFromCompleted_ResultOnly_ResetsScore()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateSeason());
        match.EnterFinalResult(3, 2, MatchDecision.Overtime);

        match.ReopenFromCompleted();

        match.Status.Should().Be(FloorballMatchStatus.InProgress);
        match.IsResultOnly.Should().BeFalse();
        match.HomeScore.Should().Be(0);
        match.AwayScore.Should().Be(0);
        match.PeriodScores.Should().NotContain(ps => ps.PeriodNumber > match.MatchRules.NumberOfPeriods);
    }

    [Fact]
    public void Start_TournamentWithRelaxedRequirements_StartsWithoutOfficialsOrGoalies()
    {
        FloorballTournament tournament = FloorballTestHelpers.CreateTournament();
        tournament.SetMatchStartRequirements(requireOfficials: false, requireLineup: false);
        FloorballMatch match = CreateTeamsOnlyMatch(tournament);

        match.Start();

        match.Status.Should().Be(FloorballMatchStatus.InProgress);
    }

    [Fact]
    public void Start_TournamentWithDefaultRequirements_NeedsOfficials()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateTournament());

        Action act = () => match.Start();

        act.Should().Throw<InvalidOperationException>().WithMessage("*officials*");
    }

    [Fact]
    public void SetPlayoffInfo_PlacementPositionOnSemifinal_Throws()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateTournament());

        Action act = () => match.SetPlayoffInfo(FloorballPlayoffRound.SemiFinal, 0, null, null, placementPosition: 3);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void IsChampionshipBracketMatch_PlacementGame_IsFalse()
    {
        FloorballMatch match = CreateTeamsOnlyMatch(FloorballTestHelpers.CreateTournament());

        match.SetPlayoffInfo(FloorballPlayoffRound.PlacementGame, 0, null, null, placementPosition: 5, label: "5th place");

        match.IsChampionshipBracketMatch.Should().BeFalse();
        match.TournamentStage.Should().Be(FloorballTournamentStage.Placement);
        match.PlayoffLabel.Should().Be("5th place");
    }

    private static FloorballMatch CreateTeamsOnlyMatch(FloorballCompetition competition)
    {
        FloorballTeam home = FloorballTestHelpers.CreateTeam("Home");
        FloorballTeam away = FloorballTestHelpers.CreateTeam("Away");
        if (competition is FloorballSeason season)
        {
            season.AddTeam(home);
            season.AddTeam(away);
        }
        return FloorballTestHelpers.CreateMatch(competition, home, away);
    }
}
