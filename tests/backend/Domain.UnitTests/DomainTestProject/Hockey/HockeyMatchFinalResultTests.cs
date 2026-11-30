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

    private static HockeyMatch CreateMatch()
    {
        HockeyTeam homeTeam = HockeyTestHelpers.CreateTeam("Home");
        HockeyTeam awayTeam = HockeyTestHelpers.CreateTeam("Away");
        (HockeyMatch match, _, _) = HockeyTestHelpers.CreateMatchWithSides(homeTeam, awayTeam);
        return match;
    }
}
