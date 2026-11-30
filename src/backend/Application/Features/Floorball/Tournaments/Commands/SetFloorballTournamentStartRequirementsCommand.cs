using Application.Common;
using Application.Features.Floorball.Tournaments.DTOs;
using MediatR;

namespace Application.Features.Floorball.Tournaments.Commands;

/// <summary>
/// Sets what a match of the tournament needs before it can start. Allowed while the tournament runs.
/// </summary>
/// <param name="CompetitionId">Tournament id.</param>
/// <param name="RequireOfficials">Whether at least one official is required.</param>
/// <param name="RequireLineup">Whether both active goalies are required.</param>
public record SetFloorballTournamentStartRequirementsCommand(
    Guid CompetitionId,
    bool RequireOfficials,
    bool RequireLineup) : IRequest<Result<FloorballTournamentDto>>;
