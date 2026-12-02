using Application.Common;
using Application.Features.Hockey.Matches.DTOs;
using Application.Features.Hockey.Tournaments.DTOs;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using MediatR;

namespace Application.Features.Hockey.Tournaments.Commands;

/// <summary>
/// Sets what a match of the tournament needs before it can start. Allowed while the tournament runs.
/// </summary>
/// <param name="TournamentId">Tournament id.</param>
/// <param name="RequireOfficials">Whether officials are required.</param>
/// <param name="RequireLineup">Whether both goalies are required.</param>
public record SetHockeyTournamentStartRequirementsCommand(
    Guid TournamentId,
    bool RequireOfficials,
    bool RequireLineup) : IRequest<Result<HockeyTournamentDto>>;

/// <summary>
/// Playoff or placement match fields an admin enters by hand.
/// </summary>
/// <param name="Round">Playoff round, including <see cref="HockeyPlayoffRound.PlacementGame"/>.</param>
/// <param name="Order">Position of the match within its round (0-based).</param>
/// <param name="HomeTeamId">Home team (team id), or null while it is not known.</param>
/// <param name="AwayTeamId">Away team (team id), or null while it is not known.</param>
/// <param name="ScheduledDateTime">Match start time.</param>
/// <param name="Venue">Venue; the tournament venue when empty.</param>
/// <param name="NextMatchId">Match the winner advances to.</param>
/// <param name="NextMatchSlot">Slot the winner takes in the next match.</param>
/// <param name="PlacementPosition">Placing a placement game decides (for example 5).</param>
/// <param name="Label">Optional label shown with the match.</param>
public record HockeyPlayoffMatchInput(
    HockeyPlayoffRound Round,
    int Order,
    Guid? HomeTeamId,
    Guid? AwayTeamId,
    DateTime ScheduledDateTime,
    string? Venue,
    Guid? NextMatchId,
    HockeyTeamSlot? NextMatchSlot,
    int? PlacementPosition,
    string? Label);

/// <summary>
/// Adds a playoff or placement match to a hockey tournament by hand.
/// </summary>
public record CreateHockeyTournamentPlayoffMatchCommand(
    Guid TournamentId,
    HockeyPlayoffMatchInput Match) : IRequest<Result<HockeyMatchDto>>;

/// <summary>
/// Changes a playoff or placement match that has not started.
/// </summary>
public record UpdateHockeyTournamentPlayoffMatchCommand(
    Guid TournamentId,
    Guid MatchId,
    HockeyPlayoffMatchInput Match) : IRequest<Result<HockeyMatchDto>>;

/// <summary>
/// Turns a group match of the tournament into a playoff or placement match. The match leaves its
/// group and no longer counts toward standings. A played match keeps its result.
/// </summary>
public record ConvertHockeyMatchToPlayoffMatchCommand(
    Guid TournamentId,
    Guid MatchId,
    HockeyPlayoffRound Round,
    int Order,
    int? PlacementPosition,
    string? Label) : IRequest<Result<HockeyMatchDto>>;
