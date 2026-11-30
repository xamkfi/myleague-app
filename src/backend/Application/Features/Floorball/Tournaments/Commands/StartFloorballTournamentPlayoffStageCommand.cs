using Application.Common;
using Application.Features.Floorball.Tournaments.DTOs;
using MediatR;

namespace Application.Features.Floorball.Tournaments.Commands;

/// <summary>
/// Command for starting the tournament playoff stage (GroupStage -> PlayoffStage)
/// </summary>
/// <param name="CompetitionId">Tournament id.</param>
/// <param name="GenerateBracket">When false, only the status changes and the admin adds the playoff matches by hand.</param>
public record StartFloorballTournamentPlayoffStageCommand(
    Guid CompetitionId,
    bool GenerateBracket = true) : IRequest<Result<FloorballTournamentDto>>;
