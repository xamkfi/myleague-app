using Application.Common;
using Application.Features.Hockey.Matches.DTOs;
using Domain.Enums.Common;
using MediatR;

namespace Application.Features.Hockey.Matches.Commands;

/// <summary>
/// Finishes a hockey match with only its final result, without events. The match does not need
/// to be started first.
/// </summary>
/// <param name="MatchId">Match id.</param>
/// <param name="HomeGoals">Home team goals.</param>
/// <param name="AwayGoals">Away team goals.</param>
/// <param name="Decision">How the match was decided.</param>
public record EnterHockeyMatchFinalResultCommand(
    Guid MatchId,
    int HomeGoals,
    int AwayGoals,
    MatchDecision Decision) : IRequest<Result<HockeyMatchDto>>;
