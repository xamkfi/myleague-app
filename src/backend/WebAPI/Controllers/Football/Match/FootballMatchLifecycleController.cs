using Domain.Constants;
using Application.Common;
using Application.Features.Football.Matches.Commands;
using Application.Features.Football.Matches.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Controllers.Common;
using WebAPI.Models.Common;
using WebAPI.Models.Football;

namespace WebAPI.Controllers.Football.Match;

/// <summary>
/// Controller for football match lifecycle operations
/// </summary>
[Route("api/football-matches/{matchId:guid}")]
[Authorize(Roles = AuthRoles.MatchOperators)]
public class FootballMatchLifecycleController : BaseApiController
{
    private readonly IMediator _mediator;
    private readonly ILogger<FootballMatchLifecycleController> _logger;

    /// <summary>
    /// Initializes a new instance of the FootballMatchLifecycleController class
    /// </summary>
    public FootballMatchLifecycleController(
        IMediator mediator,
        ILogger<FootballMatchLifecycleController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Start match
    /// </summary>
    [HttpPut("start")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> StartMatch(
        Guid matchId,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(new StartFootballMatchCommand(matchId), cancellationToken);
        return HandleResult(result, "Football match started successfully", "Failed to start football match");
    }

    /// <summary>
    /// Complete match
    /// </summary>
    [HttpPut("complete")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> CompleteMatch(
        Guid matchId,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(new CompleteFootballMatchCommand(matchId), cancellationToken);
        return HandleResult(result, "Completed football match successfully", "Failed to complete football match");
    }

    /// <summary>
    /// Completes a football match with only its final result, without events. The match does not
    /// need to be started, and no lineups or officials are needed. Overtime means extra time and
    /// shootout means a penalty shootout.
    /// </summary>
    [HttpPut("final-result")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> EnterFinalResult(
        Guid matchId,
        [FromBody] EnterMatchFinalResultRequest request,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(
            new EnterFootballMatchFinalResultCommand(matchId, request.HomeGoals, request.AwayGoals, request.Decision),
            cancellationToken);
        return HandleResult(result, "Final result entered successfully", "Failed to enter final result");
    }

    /// <summary>
    /// Reopen match
    /// </summary>
    [HttpPut("reopen")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> ReopenMatch(
        Guid matchId,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(new ReopenFootballMatchCommand(matchId), cancellationToken);
        return HandleResult(result, "Reopened football match successfully", "Failed to reopen football match");
    }

    /// <summary>
    /// Corrects the phase of play that decided a match in progress (a completed match is reopened
    /// first). Standings points depend on it. When the score is not level and the target phase has no
    /// goals yet, the deciding goal is moved there.
    /// </summary>
    [HttpPut("decided-in")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> SetDecidedIn(
        Guid matchId,
        [FromBody] SetMatchDecisionRequest request,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(
            new SetFootballMatchDecisionCommand(matchId, request.Decision), cancellationToken);
        return HandleResult(result, "Match decision updated successfully", "Failed to update match decision");
    }

    /// <summary>
    /// Puts a match that was started by mistake back to Scheduled. Allowed only while the match
    /// is in progress with a 0-0 score and no recorded events.
    /// </summary>
    [HttpPut("revert-to-scheduled")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> RevertToScheduled(
        Guid matchId,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(new RevertFootballMatchToScheduledCommand(matchId), cancellationToken);
        return HandleResult(result, "Reverted football match to not started", "Failed to revert football match");
    }

    /// <summary>
    /// Postpone
    /// </summary>
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [HttpPost("postpone")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> Postpone(
        Guid matchId,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(new PostponeFootballMatchCommand(matchId), cancellationToken);
        return HandleResult(result, "Match postponed successfully", "Failed to postpone match");
    }

    /// <summary>
    /// Cancel
    /// </summary>
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [HttpPost("cancel")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> Cancel(
        Guid matchId,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(new CancelFootballMatchCommand(matchId), cancellationToken);
        return HandleResult(result, "Match canceled successfully", "Failed to cancel match");
    }

    /// <summary>
    /// Reactivate
    /// </summary>
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [HttpPost("reactivate")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> Reactivate(
        Guid matchId,
        CancellationToken cancellationToken)
    {
        Result<FootballMatchDto> result = await _mediator.Send(new ReactivateFootballMatchCommand(matchId), cancellationToken);
        return HandleResult(result, "Match reactivated successfully", "Failed to reactivate match");
    }

    /// <summary>
    /// Assign teams
    /// </summary>
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [HttpPut("teams")]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> AssignTeams(
        Guid matchId,
        [FromBody] AssignMatchTeamsRequest request,
        CancellationToken cancellationToken)
    {
        AssignFootballMatchTeamsCommand command = new(matchId, request.HomeTeamId, request.AwayTeamId);
        Result<FootballMatchDto> result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result, "Match teams updated successfully", "Failed to update match teams");
    }
}
