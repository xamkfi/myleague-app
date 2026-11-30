using Application.Common;
using Application.Features.Football.Matches.DTOs;
using Domain.Enums.Common;
using MediatR;

namespace Application.Features.Football.Matches.Commands;

/// <summary>
/// Completes a football match with only its final result, without events. The match does not
/// need to be started first.
/// </summary>
/// <param name="Id">Match id.</param>
/// <param name="HomeGoals">Home team goals.</param>
/// <param name="AwayGoals">Away team goals.</param>
/// <param name="Decision">How the match was decided (overtime means extra time, shootout means penalties).</param>
public record EnterFootballMatchFinalResultCommand(
    Guid Id,
    int HomeGoals,
    int AwayGoals,
    MatchDecision Decision) : IRequest<Result<FootballMatchDto>>;
