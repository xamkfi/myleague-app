using Domain.Entities.Hockey.Matches;
using Domain.Entities.Hockey.Teams;
using Domain.Enums.Common;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using Domain.Entities.Hockey.Statistics;
using Domain.Services.Hockey;

namespace DomainTestProject.Hockey;

/// <summary>
/// Result-only entry and placement games on a hockey match.
/// </summary>
public class HockeyMatchFinalResultTests
{
    [Fact]
    public void EnterFinalResult_ScheduledMatch_FinishesWithInferredResult()
    {
        HockeyMatch match = CreateMatch();

        match.EnterFinalResult(2, 3, MatchDecision.Shootout);

        match.Status.Should().Be(HockeyMatchStatus.Finished);
        match.HomeScore.Should().Be(2);
        match.AwayScore.Should().Be(3);
        match.IsResultOnly.Should().BeTrue();
        match.ResultType.Should().Be(HockeyMatchResultType.ShootoutAwayWin);
    }

    [Fact]
    public void EnterFinalResult_PlayoffDraw_Throws()
    {
        HockeyMatch match = CreateMatch();
        match.SetPlayoffInfo(HockeyPlayoffRound.PlacementGame, 0, null, null, placementPosition: 5);

        Action act = () => match.EnterFinalResult(2, 2, MatchDecision.Regulation);

        act.Should().Throw<InvalidOperationException>().WithMessage("*draw*");
    }

    [Fact]
    public void EnterFinalResult_FinishedMatch_Throws()
    {
        HockeyMatch match = CreateMatch();
        match.EnterFinalResult(1, 0, MatchDecision.Regulation);

        Action act = () => match.EnterFinalResult(2, 0, MatchDecision.Regulation);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void SetStatus_ReopenResultOnly_ResetsScore()
    {
        HockeyMatch match = CreateMatch();
        match.EnterFinalResult(4, 1, MatchDecision.Regulation);

        match.SetStatus(HockeyMatchStatus.InProgress);

        match.IsResultOnly.Should().BeFalse();
        match.HomeScore.Should().Be(0);
        match.AwayScore.Should().Be(0);
    }

    [Fact]
    public void IsChampionshipBracketMatch_PlacementGame_IsFalse()
    {
        HockeyMatch match = CreateMatch();

        match.SetPlayoffInfo(HockeyPlayoffRound.PlacementGame, 0, null, null, placementPosition: 7, label: "7th place");

        match.IsChampionshipBracketMatch.Should().BeFalse();
        match.IsPlayoffBracketMatch.Should().BeTrue();
        match.PlacementPosition.Should().Be(7);
    }

    [Fact]
    public void BuildMatchTeamStatistics_ResultOnly_UsesEnteredScore()
    {
        HockeyMatch match = CreateMatch();
        match.EnterFinalResult(5, 2, MatchDecision.Regulation);

        HockeyMatchTeamStatistics home = HockeyStatisticsCalculationService.BuildMatchTeamStatistics(match, match.HomeMatchTeam!);

        home.GoalsFor.Should().Be(5);
        home.GoalsAgainst.Should().Be(2);
    }

    [Fact]
    public void ConvertToPlayoffMatch_FinishedGroupMatch_StopsCountingTowardStandings()
    {
        HockeyMatch match = CreateGroupMatch();
        match.EnterFinalResult(4, 2, MatchDecision.Regulation);

        match.ConvertToPlayoffMatch(HockeyPlayoffRound.PlacementGame, 0, placementPosition: 5, label: "5th place");

        match.MatchType.Should().Be(HockeyMatchType.TournamentPlayoff);
        match.TournamentGroupId.Should().BeNull();
        match.CountsTowardStandings.Should().BeFalse();
        match.PlacementPosition.Should().Be(5);
        match.HomeScore.Should().Be(4);
    }

    [Fact]
    public void ConvertToPlayoffMatch_FinishedDraw_Throws()
    {
        HockeyMatch match = CreateGroupMatch();
        match.EnterFinalResult(1, 1, MatchDecision.Regulation);

        Action act = () => match.ConvertToPlayoffMatch(HockeyPlayoffRound.SemiFinal, 0, null, null);

        act.Should().Throw<InvalidOperationException>().WithMessage("*draw*");
    }

    [Fact]
    public void ConvertToPlayoffMatch_LeagueMatch_Throws()
    {
        HockeyMatch match = CreateMatch();

        Action act = () => match.ConvertToPlayoffMatch(HockeyPlayoffRound.Final, 0, null, null);

        act.Should().Throw<InvalidOperationException>().WithMessage("*group match*");
    }

    private static HockeyMatch CreateGroupMatch()
    {
        Domain.Entities.Hockey.Competitions.HockeyTournament tournament = HockeyTestHelpers.CreateTournament();
        HockeyTeam home = HockeyTestHelpers.CreateTeam("Home");
        HockeyTeam away = HockeyTestHelpers.CreateTeam("Away");
        HockeyMatch match = new HockeyMatch(
            new DateTime(2026, 10, 1, 18, 0, 0, DateTimeKind.Utc),
            HockeyMatchType.TournamentGroup,
            competitionId: tournament.Id,
            tournamentGroupId: Guid.NewGuid());
        match.AssignMatchTeam(home.Id, HockeyTeamSlot.Home, tournament.AddTeam(home.Id));
        match.AssignMatchTeam(away.Id, HockeyTeamSlot.Away, tournament.AddTeam(away.Id));
        return match;
    }

    private static HockeyMatch CreateMatch()
    {
        HockeyTeam homeTeam = HockeyTestHelpers.CreateTeam("Home");
        HockeyTeam awayTeam = HockeyTestHelpers.CreateTeam("Away");
        (HockeyMatch match, _, _) = HockeyTestHelpers.CreateMatchWithSides(homeTeam, awayTeam);
        return match;
    }
}
