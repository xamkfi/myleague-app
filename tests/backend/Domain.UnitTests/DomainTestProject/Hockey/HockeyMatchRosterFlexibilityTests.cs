using Domain.Entities.Hockey.Matches;
using Domain.Entities.Hockey.Teams;
using Domain.Enums.Hockey.Matches;
using Domain.Enums.Hockey.Teams;
using Domain.Services.Hockey;
using Domain.ValueObjects.Hockey.Rules;

namespace DomainTestProject.Hockey;

/// <summary>
/// Players without a jersey number can be dressed, and any dressed player can keep goal.
/// </summary>
public class HockeyMatchRosterFlexibilityTests
{
    [Fact]
    public void SyncPlayerSelection_DressesPlayersWithoutJerseyNumber()
    {
        HockeyTeam homeTeam = HockeyTestHelpers.CreateTeam("Wolves");
        (HockeyMatch match, HockeyMatchTeam home, _) =
            HockeyTestHelpers.CreateMatchWithSides(homeTeam, HockeyTestHelpers.CreateTeam("Bears"));
        HockeyTeamPlayer goalie = HockeyTestHelpers.AddRosterPlayer(
            homeTeam, position: HockeyPosition.Goalie, jerseyNumber: null);
        HockeyTeamPlayer skater = HockeyTestHelpers.AddRosterPlayer(homeTeam, jerseyNumber: null);

        HockeyMatchPlayerSelection selection = match.SyncPlayerSelection(
            home.Id, [goalie, skater], HockeyPlayerSelectionSource.Manual);

        selection.ActivePlayers.Should().OnlyContain(player => player.JerseyNumber == null);
        HockeyRosterValidationService.ValidateMatchSelection(selection, HockeyRosterRules.Default())
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public void SyncPlayerSelection_MakesFieldPlayerTheGoalie()
    {
        HockeyTeam homeTeam = HockeyTestHelpers.CreateTeam("Wolves");
        (HockeyMatch match, HockeyMatchTeam home, _) =
            HockeyTestHelpers.CreateMatchWithSides(homeTeam, HockeyTestHelpers.CreateTeam("Bears"));
        HockeyTeamPlayer skater = HockeyTestHelpers.AddRosterPlayer(homeTeam, jerseyNumber: 10);

        HockeyMatchPlayerSelection selection = match.SyncPlayerSelection(
            home.Id, [skater], HockeyPlayerSelectionSource.Manual, goalieTeamPlayerId: skater.Id);

        HockeyMatchActivePlayer goalie = selection.ActivePlayers.Single();
        goalie.IsGoalie.Should().BeTrue();
        home.SetActiveGoalie(goalie);
        HockeyRosterValidationService.ValidateMatchSelection(selection, HockeyRosterRules.Default())
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public void SyncPlayerSelection_ReturnsFieldPlayerToSkating_WhenAnotherGoalieIsChosen()
    {
        HockeyTeam homeTeam = HockeyTestHelpers.CreateTeam("Wolves");
        (HockeyMatch match, HockeyMatchTeam home, _) =
            HockeyTestHelpers.CreateMatchWithSides(homeTeam, HockeyTestHelpers.CreateTeam("Bears"));
        HockeyTeamPlayer first = HockeyTestHelpers.AddRosterPlayer(homeTeam, jerseyNumber: 10);
        HockeyTeamPlayer second = HockeyTestHelpers.AddRosterPlayer(homeTeam, jerseyNumber: 11);
        HockeyMatchPlayerSelection selection = match.SyncPlayerSelection(
            home.Id, [first, second], HockeyPlayerSelectionSource.Manual, goalieTeamPlayerId: first.Id);
        HockeyMatchActivePlayer firstActive = selection.ActivePlayers.Single(p => p.TeamPlayerId == first.Id);
        home.SetActiveGoalie(firstActive);

        match.SyncPlayerSelection(
            home.Id, [first, second], HockeyPlayerSelectionSource.Manual, goalieTeamPlayerId: second.Id);

        firstActive.IsGoalie.Should().BeFalse();
        home.ActiveGoalieMatchPlayerId.Should().BeNull();
    }

    [Fact]
    public void SyncPlayerSelection_RejectsGoalieWhoIsNotDressed()
    {
        HockeyTeam homeTeam = HockeyTestHelpers.CreateTeam("Wolves");
        (HockeyMatch match, HockeyMatchTeam home, _) =
            HockeyTestHelpers.CreateMatchWithSides(homeTeam, HockeyTestHelpers.CreateTeam("Bears"));
        HockeyTeamPlayer skater = HockeyTestHelpers.AddRosterPlayer(homeTeam, jerseyNumber: 10);

        Action act = () => match.SyncPlayerSelection(
            home.Id, [skater], HockeyPlayerSelectionSource.Manual, goalieTeamPlayerId: Guid.NewGuid());

        act.Should().Throw<InvalidOperationException>().WithMessage("*goalkeeper*");
    }
}
