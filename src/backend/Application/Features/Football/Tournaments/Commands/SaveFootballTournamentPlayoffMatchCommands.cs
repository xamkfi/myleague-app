using Application.Common;
using Application.Features.Football.Matches.DTOs;
using Domain.Enums.Football;
using MediatR;

namespace Application.Features.Football.Tournaments.Commands;

/// <summary>
/// Playoff or placement match fields an admin enters by hand.
/// </summary>
/// <param name="Round">Playoff round, including <see cref="FootballPlayoffRound.PlacementGame"/>.</param>
/// <param name="Order">Position of the match within its round (0-based).</param>
/// <param name="HomeTeamId">Home team, or null while it is not known.</param>
/// <param name="AwayTeamId">Away team, or null while it is not known.</param>
/// <param name="ScheduledDateTime">Match start time.</param>
/// <param name="Venue">Venue; the tournament venue when empty.</param>
/// <param name="NextMatchId">Match the winner advances to.</param>
/// <param name="NextMatchSlot">Slot the winner takes in the next match.</param>
/// <param name="PlacementPosition">Placing a placement game decides (for example 5).</param>
/// <param name="Label">Optional label shown with the match.</param>
public record FootballPlayoffMatchInput(
    FootballPlayoffRound Round,
    int Order,
    Guid? HomeTeamId,
    Guid? AwayTeamId,
    DateTime ScheduledDateTime,
    string? Venue,
    Guid? NextMatchId,
    FootballPlayoffSlot? NextMatchSlot,
    int? PlacementPosition,
    string? Label);

/// <summary>
/// Adds a playoff or placement match to a tournament by hand.
/// </summary>
public record CreateFootballTournamentPlayoffMatchCommand(
    Guid CompetitionId,
    FootballPlayoffMatchInput Match) : IRequest<Result<FootballMatchDto>>;

/// <summary>
/// Changes a playoff or placement match that has not started.
/// </summary>
public record UpdateFootballTournamentPlayoffMatchCommand(
    Guid CompetitionId,
    Guid MatchId,
    FootballPlayoffMatchInput Match) : IRequest<Result<FootballMatchDto>>;

/// <summary>
/// Turns a group match of the tournament into a playoff or placement match. The match leaves its
/// group and the group standings. A played match keeps its result.
/// </summary>
public record ConvertFootballMatchToPlayoffMatchCommand(
    Guid CompetitionId,
    Guid MatchId,
    FootballPlayoffRound Round,
    int Order,
    int? PlacementPosition,
    string? Label) : IRequest<Result<FootballMatchDto>>;
