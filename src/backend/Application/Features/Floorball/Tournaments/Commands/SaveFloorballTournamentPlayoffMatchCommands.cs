using Application.Common;
using Application.Features.Floorball.Matches.DTOs;
using Domain.Enums.Floorball;
using MediatR;

namespace Application.Features.Floorball.Tournaments.Commands;

/// <summary>
/// Playoff or placement match fields an admin enters by hand.
/// </summary>
/// <param name="Round">Playoff round, including <see cref="FloorballPlayoffRound.PlacementGame"/>.</param>
/// <param name="Order">Position of the match within its round (0-based).</param>
/// <param name="HomeTeamId">Home team, or null while it is not known.</param>
/// <param name="AwayTeamId">Away team, or null while it is not known.</param>
/// <param name="ScheduledDateTime">Match start time.</param>
/// <param name="Venue">Venue; the tournament venue when empty.</param>
/// <param name="NextMatchId">Match the winner advances to.</param>
/// <param name="NextMatchSlot">Slot the winner takes in the next match.</param>
/// <param name="PlacementPosition">Placing a placement game decides (for example 5).</param>
/// <param name="Label">Optional label shown with the match.</param>
public record FloorballPlayoffMatchInput(
    FloorballPlayoffRound Round,
    int Order,
    Guid? HomeTeamId,
    Guid? AwayTeamId,
    DateTime ScheduledDateTime,
    string? Venue,
    Guid? NextMatchId,
    FloorballPlayoffSlot? NextMatchSlot,
    int? PlacementPosition,
    string? Label);

/// <summary>
/// Adds a playoff or placement match to a tournament by hand.
/// </summary>
public record CreateFloorballTournamentPlayoffMatchCommand(
    Guid CompetitionId,
    FloorballPlayoffMatchInput Match) : IRequest<Result<FloorballMatchDto>>;

/// <summary>
/// Changes a playoff or placement match that has not started.
/// </summary>
public record UpdateFloorballTournamentPlayoffMatchCommand(
    Guid CompetitionId,
    Guid MatchId,
    FloorballPlayoffMatchInput Match) : IRequest<Result<FloorballMatchDto>>;

/// <summary>
/// Turns a group match of the tournament into a playoff or placement match. The match leaves its
/// group and the group standings. A played match keeps its result.
/// </summary>
public record ConvertFloorballMatchToPlayoffMatchCommand(
    Guid CompetitionId,
    Guid MatchId,
    FloorballPlayoffRound Round,
    int Order,
    int? PlacementPosition,
    string? Label) : IRequest<Result<FloorballMatchDto>>;
