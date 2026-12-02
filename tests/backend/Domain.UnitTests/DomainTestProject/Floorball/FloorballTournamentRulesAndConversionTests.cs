using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Common;
using Domain.Enums.Floorball;
using Domain.ValueObjects.Floorball;

namespace DomainTestProject.Floorball;

/// <summary>
/// Tournament rule changes after matches exist, and turning a group match into a playoff match.
/// </summary>
public class FloorballTournamentRulesAndConversionTests
{
    [Fact]
    public void UpdateTournamentRules_UnchangedRulesWithMatches_DoesNothing()
    {
        FloorballTournament tournament = FloorballTestHelpers.CreateTournament();
        AddGroupMatch(tournament);

        Action act = () => tournament.UpdateTournamentRules(Rules(hasPlayoffStage: true));

        act.Should().NotThrow();
    }

    [Fact]
    public void UpdateTournamentRules_TurnOnPlayoffsAfterGroupMatches_Succeeds()
    {
        FloorballTournament tournament = FloorballTestHelpers.CreateTournament();
        tournament.UpdateTournamentRules(Rules(hasPlayoffStage: false));
        AddGroupMatch(tournament);

        tournament.UpdateTournamentRules(Rules(hasPlayoffStage: true, hasThirdPlaceMatch: true));

        tournament.TournamentRules.HasPlayoffStage.Should().BeTrue();
        tournament.TournamentRules.HasThirdPlaceMatch.Should().BeTrue();
    }

    [Fact]
    public void UpdateTournamentRules_ChangeGroupRulesAfterGroupMatches_Throws()
    {
        FloorballTournament tournament = FloorballTestHelpers.CreateTournament();
        AddGroupMatch(tournament);

        Action act = () => tournament.UpdateTournamentRules(Rules(hasPlayoffStage: true, groupPeriods: 3));

        act.Should().Throw<InvalidOperationException>().WithMessage("*group stage*");
    }

    [Fact]
    public void UpdateTournamentRules_ChangePlayoffSettingsAfterPlayoffMatch_Throws()
    {
        FloorballTournament tournament = FloorballTestHelpers.CreateTournament();
        FloorballMatch playoff = FloorballTestHelpers.CreateMatch(tournament, null, null);
        playoff.SetPlayoffInfo(FloorballPlayoffRound.Final, 0, null, null);
        tournament.AddMatch(playoff);

        Action act = () => tournament.UpdateTournamentRules(Rules(hasPlayoffStage: true, hasThirdPlaceMatch: true));

        act.Should().Throw<InvalidOperationException>().WithMessage("*playoff*");
    }

    [Fact]
    public void ConvertToPlayoffMatch_CompletedGroupMatch_LeavesGroupAndKeepsResult()
    {
        FloorballMatch match = CreateGroupMatchWithTeams();
        match.EnterFinalResult(3, 1, MatchDecision.Regulation);

        match.ConvertToPlayoffMatch(FloorballPlayoffRound.PlacementGame, 0, placementPosition: 5, label: "5th place");

        match.TournamentGroupId.Should().BeNull();
        match.PlayoffRound.Should().Be(FloorballPlayoffRound.PlacementGame);
        match.PlacementPosition.Should().Be(5);
        match.TournamentStage.Should().Be(FloorballTournamentStage.Placement);
        match.HomeScore.Should().Be(3);
        match.Status.Should().Be(FloorballMatchStatus.Completed);
    }

    [Fact]
    public void ConvertToPlayoffMatch_CompletedDraw_Throws()
    {
        FloorballMatch match = CreateGroupMatchWithTeams();
        match.EnterFinalResult(2, 2, MatchDecision.Regulation);

        Action act = () => match.ConvertToPlayoffMatch(FloorballPlayoffRound.SemiFinal, 0, null, null);

        act.Should().Throw<InvalidOperationException>().WithMessage("*draw*");
    }

    [Fact]
    public void ConvertToPlayoffMatch_PlayoffMatch_Throws()
    {
        FloorballMatch match = CreateGroupMatchWithTeams();
        match.ConvertToPlayoffMatch(FloorballPlayoffRound.SemiFinal, 0, null, null);

        Action act = () => match.ConvertToPlayoffMatch(FloorballPlayoffRound.Final, 0, null, null);

        act.Should().Throw<InvalidOperationException>().WithMessage("*group match*");
    }

    private static FloorballTournamentRules Rules(bool hasPlayoffStage, bool hasThirdPlaceMatch = false, int groupPeriods = 2)
    {
        FloorballMatchRules defaults = FloorballMatchRules.Default();
        FloorballMatchRules groupRules = new FloorballMatchRules(
            groupPeriods,
            defaults.PeriodDurationMinutes,
            defaults.AllowOvertime,
            defaults.OvertimeDurationMinutes,
            defaults.AllowShootout);
        return new FloorballTournamentRules(groupRules, FloorballMatchRules.Default(), 2, hasPlayoffStage, hasThirdPlaceMatch);
    }

    private static void AddGroupMatch(FloorballTournament tournament)
    {
        FloorballMatch match = FloorballTestHelpers.CreateMatch(tournament, null, null);
        match.SetTournamentInfo(FloorballTournamentStage.GroupStage, Guid.NewGuid());
        tournament.AddMatch(match);
    }

    private static FloorballMatch CreateGroupMatchWithTeams()
    {
        FloorballTournament tournament = FloorballTestHelpers.CreateTournament();
        FloorballTeam home = FloorballTestHelpers.CreateTeam("Home");
        FloorballTeam away = FloorballTestHelpers.CreateTeam("Away");
        FloorballMatch match = FloorballTestHelpers.CreateMatch(tournament, home, away);
        match.SetTournamentInfo(FloorballTournamentStage.GroupStage, Guid.NewGuid());
        return match;
    }
}
