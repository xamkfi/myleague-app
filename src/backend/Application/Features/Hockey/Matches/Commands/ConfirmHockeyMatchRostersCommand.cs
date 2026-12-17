using Application.Common;
using Application.Features.Hockey.Matches.DTOs;
using Domain.Enums.Hockey.Matches;
using MediatR;

namespace Application.Features.Hockey.Matches.Commands;

/// <summary>
/// Sets and confirms the match-day rosters of several match sides at once, with each side's goalie
/// as its active goalie. Either every side is saved or none is.
/// </summary>
public record ConfirmHockeyMatchRostersCommand(
    Guid MatchId,
    IReadOnlyList<HockeyMatchRosterSide> Sides,
    Guid? ConfirmedByUserId = null,
    HockeyPlayerSelectionSource Source = HockeyPlayerSelectionSource.Manual) : IRequest<Result<HockeyMatchDto>>;

/// <summary>
/// One side of a <see cref="ConfirmHockeyMatchRostersCommand"/>.
/// </summary>
/// <param name="MatchTeamId">Match side to confirm.</param>
/// <param name="TeamPlayerIds">Team-player rows to dress.</param>
/// <param name="GoalieTeamPlayerId">Team player who keeps goal. Any dressed player is allowed.</param>
public record HockeyMatchRosterSide(
    Guid MatchTeamId,
    IReadOnlyList<Guid> TeamPlayerIds,
    Guid? GoalieTeamPlayerId);
