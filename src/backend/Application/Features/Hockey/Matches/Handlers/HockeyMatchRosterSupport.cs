using Application.Common;
using Application.Features.Hockey.Matches.DTOs;
using Domain.Entities.Hockey.Competitions;
using Domain.Entities.Hockey.Matches;
using Domain.Entities.Hockey.Teams;
using Domain.Enums.Hockey.Matches;
using Domain.Repositories.Hockey;
using Domain.Services.Hockey;
using Domain.ValueObjects.Hockey.Rules;

namespace Application.Features.Hockey.Matches.Handlers;

/// <summary>
/// Shared steps for confirming hockey match-side rosters. The caller saves the unit of work.
/// </summary>
internal static class HockeyMatchRosterSupport
{
    /// <summary>
    /// Returns the roster rules of the match's competition, or the defaults for a standalone match.
    /// </summary>
    internal static async Task<Result<HockeyRosterRules>> GetRosterRulesAsync(
        HockeyMatch match,
        IHockeyCompetitionRepository competitionRepository)
    {
        if (match.CompetitionId is not Guid competitionId)
        {
            return Result<HockeyRosterRules>.Success(HockeyRosterRules.Default());
        }

        HockeyCompetition? competition = await competitionRepository.GetByIdAsync(competitionId);
        return competition is null
            ? Result<HockeyRosterRules>.NotFound("HockeyCompetition", competitionId)
            : Result<HockeyRosterRules>.Success(competition.GetEffectiveRules().RosterRules);
    }

    /// <summary>
    /// Sets, validates and confirms one side's roster. When <paramref name="setActiveGoalie"/> is true the
    /// chosen goalie also becomes the side's active goalie. Returns null on success, otherwise the failure.
    /// </summary>
    internal static async Task<Result<HockeyMatchDto>?> ApplySideAsync(
        HockeyMatch match,
        Guid matchTeamId,
        IReadOnlyList<Guid> teamPlayerIds,
        Guid? goalieTeamPlayerId,
        HockeyPlayerSelectionSource source,
        Guid? confirmedByUserId,
        HockeyRosterRules rosterRules,
        IHockeyTeamRepository teamRepository,
        bool setActiveGoalie)
    {
        HockeyMatchTeam? matchTeam = match.MatchTeams.FirstOrDefault(t => t.Id == matchTeamId);
        if (matchTeam is null)
        {
            return Result<HockeyMatchDto>.Failure("Match team is not part of this match.");
        }

        HockeyTeam? team = await teamRepository.GetByIdAsync(matchTeam.TeamId);
        if (team is null)
        {
            return Result<HockeyMatchDto>.NotFound("HockeyTeam", matchTeam.TeamId);
        }

        List<HockeyTeamPlayer> teamPlayers = new();
        foreach (Guid teamPlayerId in teamPlayerIds.Distinct())
        {
            HockeyTeamPlayer? teamPlayer = team.Roster.FirstOrDefault(p => p.Id == teamPlayerId);
            if (teamPlayer is null)
            {
                return Result<HockeyMatchDto>.NotFound("HockeyTeamPlayer", teamPlayerId);
            }

            teamPlayers.Add(teamPlayer);
        }

        // Update the lineup in place so events recorded for kept players stay valid.
        HockeyMatchPlayerSelection selection = match.SyncPlayerSelection(
            matchTeam.Id,
            teamPlayers,
            source,
            confirmedByUserId,
            goalieTeamPlayerId);

        HockeyDomainValidationResult validation = HockeyRosterValidationService.ValidateMatchSelection(selection, rosterRules);
        if (!validation.IsValid)
        {
            return Result<HockeyMatchDto>.Failure(string.Join(" ", validation.Errors), validation.Errors);
        }

        selection.Confirm(confirmedByUserId);

        if (setActiveGoalie && goalieTeamPlayerId is Guid goalieId)
        {
            HockeyMatchActivePlayer? goalie = selection.ActivePlayers
                .FirstOrDefault(player => player.TeamPlayerId == goalieId && player.IsActive);
            if (goalie is not null && matchTeam.ActiveGoalieMatchPlayerId != goalie.Id)
            {
                matchTeam.SetActiveGoalie(goalie);
            }
        }

        return null;
    }
}
