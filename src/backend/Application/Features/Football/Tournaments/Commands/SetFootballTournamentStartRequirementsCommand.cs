using Application.Common;
using Application.Features.Football.Tournaments.DTOs;
using MediatR;

namespace Application.Features.Football.Tournaments.Commands;

/// <summary>
/// Sets what a match of the tournament needs before it can start. Allowed while the tournament runs.
/// </summary>
/// <param name="CompetitionId">Tournament id.</param>
/// <param name="RequireOfficials">Whether at least one official is required.</param>
/// <param name="RequireLineup">Whether both lineups are required.</param>
public record SetFootballTournamentStartRequirementsCommand(
    Guid CompetitionId,
    bool RequireOfficials,
    bool RequireLineup) : IRequest<Result<FootballTournamentDto>>;
