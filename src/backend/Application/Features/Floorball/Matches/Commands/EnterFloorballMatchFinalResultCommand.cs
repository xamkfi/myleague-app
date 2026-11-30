using Application.Common;
using Application.Features.Floorball.Matches.DTOs;
using Domain.Enums.Common;
using MediatR;

namespace Application.Features.Floorball.Matches.Commands;

/// <summary>
/// Completes a floorball match with only its final result, without events. The match does not
/// need to be started first.
/// </summary>
/// <param name="Id">Match id.</param>
/// <param name="HomeGoals">Home team goals.</param>
/// <param name="AwayGoals">Away team goals.</param>
/// <param name="Decision">How the match was decided.</param>
public record EnterFloorballMatchFinalResultCommand(
    Guid Id,
    int HomeGoals,
    int AwayGoals,
    MatchDecision Decision) : IRequest<Result<FloorballMatchDto>>;
