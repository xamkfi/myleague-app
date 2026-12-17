using Domain.Constants;
using Application.Common;
using Application.Features.Football.Tournaments.Commands;
using Application.Features.Football.Tournaments.DTOs;
using Application.Features.Football.Tournaments.Queries;
using Application.Features.Football.Matches.DTOs;
using Domain.Enums.Football;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Controllers.Common;
using WebAPI.Models.Common;
using WebAPI.Models.Football;

namespace WebAPI.Controllers.Football;

/// <summary>
/// Controller for managing football tournaments
/// </summary>
[Route("api/[controller]")]
public class FootballTournamentController : BaseApiController
{
    private readonly IMediator _mediator;
    private readonly ILogger<FootballTournamentController> _logger;

    /// <summary>
    /// Initializes a new instance of the FootballTournamentController class
    /// </summary>
    public FootballTournamentController(IMediator mediator, ILogger<FootballTournamentController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    private static IReadOnlyList<FootballPlayoffScheduleSlotInput>? MapPlayoffSchedule(List<PlayoffScheduleSlotRequest>? slots)
    {
        if (slots == null)
        {
            return null;
        }
        return slots
            .Select(s => new FootballPlayoffScheduleSlotInput(s.Round, s.Order, s.ScheduledDateTime, s.Venue))
            .ToList();
    }

    /// <summary>
    /// Get all tournaments
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<FootballTournamentDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<List<FootballTournamentDto>>>> GetAllTournaments(
        [FromQuery] Domain.Enums.Common.TeamCategory? teamCategory = null,
        [FromQuery] bool includeDrafts = false)
    {
        _logger.LogInformation("Getting all football tournaments");

        GetAllFootballTournamentsQuery query = new GetAllFootballTournamentsQuery(teamCategory, IncludeDrafts(includeDrafts));
        Result<List<FootballTournamentDto>> result = await _mediator.Send(query);

        return HandleResult(result, "Football tournaments retrieved successfully", "Failed to retrieve football tournaments");
    }

    /// <summary>
    /// Get active tournaments
    /// </summary>
    [HttpGet("active")]
    [ProducesResponseType(typeof(ApiResponse<List<FootballTournamentDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<List<FootballTournamentDto>>>> GetActiveTournaments(
        [FromQuery] Domain.Enums.Common.TeamCategory? teamCategory = null)
    {
        _logger.LogInformation("Getting active football tournaments");

        GetActiveFootballTournamentsQuery query = new GetActiveFootballTournamentsQuery(teamCategory);
        Result<List<FootballTournamentDto>> result = await _mediator.Send(query);

        return HandleResult(result, "Active football tournaments retrieved successfully", "Failed to retrieve active football tournaments");
    }

    /// <summary>
    /// Get tournament by id
    /// </summary>
    [HttpGet("{competitionId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> GetTournamentById(
        Guid competitionId,
        [FromQuery] bool includeDrafts = false)
    {
        _logger.LogInformation("Getting football tournament with ID: {competitionId}", competitionId);

        GetFootballTournamentByIdQuery query = new GetFootballTournamentByIdQuery(competitionId, IncludeDrafts(includeDrafts));
        Result<FootballTournamentDto> result = await _mediator.Send(query);

        return HandleResult(result, "Football tournament retrieved successfully", "Failed to retrieve football tournament");
    }

    /// <summary>
    /// Create tournament
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> CreateTournament([FromBody] CreateFootballTournamentRequest request)
    {
        _logger.LogInformation("Creating football tournament: {name}", SanitizeForLog(request.Name));

        IReadOnlyList<FootballPlayoffScheduleSlotInput>? scheduleSlots = MapPlayoffSchedule(request.PlayoffSchedule);

        CreateFootballTournamentCommand command = new CreateFootballTournamentCommand(
            request.Name,
            request.StartDate,
            request.EndDate,
            request.Venue,
            request.ContentHtml,
            request.GroupStageNumberOfHalves,
            request.GroupStageHalfDurationMinutes,
            request.GroupStagePlayersOnField,
            request.GroupStageRequireGoalkeeper,
            request.GroupStageMaxSubstitutions,
            request.GroupStageRequireOfficialsToStart,
            request.GroupStageAllowExtraTime,
            request.GroupStageExtraTimeHalfCount,
            request.GroupStageExtraTimeHalfDurationMinutes,
            request.GroupStageAllowPenaltyShootout,
            request.PlayoffNumberOfHalves,
            request.PlayoffHalfDurationMinutes,
            request.PlayoffPlayersOnField,
            request.PlayoffRequireGoalkeeper,
            request.PlayoffMaxSubstitutions,
            request.PlayoffRequireOfficialsToStart,
            request.PlayoffAllowExtraTime,
            request.PlayoffExtraTimeHalfCount,
            request.PlayoffExtraTimeHalfDurationMinutes,
            request.PlayoffAllowPenaltyShootout,
            request.TeamsAdvancingPerGroup,
            request.HasPlayoffStage,
            request.HasThirdPlaceMatch,
            scheduleSlots,
            request.TeamCategory ?? Domain.Enums.Common.TeamCategory.Adult,
            request.LogoUrl
        );

        Result<FootballTournamentDto> result = await _mediator.Send(command);

        if (result.IsSuccess && result.Data is not null)
        {
            return CreatedAtAction(
                nameof(GetTournamentById),
                new { competitionId = result.Data.Id },
                ApiResponse<FootballTournamentDto>.SuccessResponse(result.Data, "Football tournament created successfully")
            );
        }

        return ToErrorResponse(result, "Failed to create football tournament");
    }

    /// <summary>
    /// Update tournament
    /// </summary>
    [HttpPut("{competitionId:guid}")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> UpdateTournament(Guid competitionId, [FromBody] UpdateFootballTournamentRequest request)
    {
        _logger.LogInformation("Updating football tournament with ID: {competitionId}", competitionId);

        IReadOnlyList<FootballPlayoffScheduleSlotInput>? scheduleSlots = MapPlayoffSchedule(request.PlayoffSchedule);

        UpdateFootballTournamentCommand command = new UpdateFootballTournamentCommand(
            competitionId,
            request.Name,
            request.StartDate,
            request.EndDate,
            request.Venue,
            request.ContentHtml,
            request.GroupStageNumberOfHalves,
            request.GroupStageHalfDurationMinutes,
            request.GroupStagePlayersOnField,
            request.GroupStageRequireGoalkeeper,
            request.GroupStageMaxSubstitutions,
            request.GroupStageRequireOfficialsToStart,
            request.GroupStageAllowExtraTime,
            request.GroupStageExtraTimeHalfCount,
            request.GroupStageExtraTimeHalfDurationMinutes,
            request.GroupStageAllowPenaltyShootout,
            request.PlayoffNumberOfHalves,
            request.PlayoffHalfDurationMinutes,
            request.PlayoffPlayersOnField,
            request.PlayoffRequireGoalkeeper,
            request.PlayoffMaxSubstitutions,
            request.PlayoffRequireOfficialsToStart,
            request.PlayoffAllowExtraTime,
            request.PlayoffExtraTimeHalfCount,
            request.PlayoffExtraTimeHalfDurationMinutes,
            request.PlayoffAllowPenaltyShootout,
            request.TeamsAdvancingPerGroup,
            request.HasPlayoffStage,
            request.HasThirdPlaceMatch,
            scheduleSlots,
            request.TeamCategory,
            request.LogoUrl
        );

        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Football tournament updated successfully", "Failed to update football tournament");
    }

    /// <summary>
    /// Delete tournament
    /// </summary>
    /// <param name="force">Also delete the matches, including played ones, with their statistics</param>
    [HttpDelete("{competitionId:guid}")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse>> DeleteTournament(Guid competitionId, [FromQuery] bool force = false)
    {
        _logger.LogInformation("Deleting football tournament with ID: {competitionId}", competitionId);

        DeleteFootballTournamentCommand command = new DeleteFootballTournamentCommand(competitionId, force);
        Result result = await _mediator.Send(command);

        return HandleVoidResult(result, "Football tournament deleted successfully", "Failed to delete football tournament");
    }

    /// <summary>
    /// Start tournament group stage
    /// </summary>
    [HttpPost("{competitionId:guid}/start-group-stage")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> StartTournamentGroupStage(Guid competitionId)
    {
        _logger.LogInformation("Starting group stage for football tournament with ID: {competitionId}", competitionId);

        StartFootballTournamentGroupStageCommand command = new StartFootballTournamentGroupStageCommand(competitionId);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Tournament group stage started successfully", "Failed to start tournament group stage");
    }

    /// <summary>
    /// Update playoff schedule
    /// </summary>
    [HttpPut("{competitionId:guid}/playoff-schedule")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> UpdatePlayoffSchedule(
        Guid competitionId,
        [FromBody] UpdatePlayoffScheduleRequest request)
    {
        _logger.LogInformation(
            "Updating playoff schedule for tournament {competitionId} with {slotCount} slot(s)",
            competitionId,
            request?.Slots?.Count ?? 0);

        IReadOnlyList<FootballPlayoffScheduleSlotInput> slots =
            MapPlayoffSchedule(request?.Slots) ?? Array.Empty<FootballPlayoffScheduleSlotInput>();

        UpdateFootballTournamentPlayoffScheduleCommand command =
            new UpdateFootballTournamentPlayoffScheduleCommand(competitionId, slots);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Tournament playoff schedule updated successfully", "Failed to update tournament playoff schedule");
    }

    /// <summary>
    /// Start tournament playoff stage
    /// </summary>
    /// <param name="competitionId">Tournament ID</param>
    /// <param name="generateBracket">When false, the playoff stage starts without generated matches and the admin adds them by hand</param>
    [HttpPost("{competitionId:guid}/start-playoff-stage")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> StartTournamentPlayoffStage(Guid competitionId, [FromQuery] bool generateBracket = true)
    {
        _logger.LogInformation("Starting playoff stage for football tournament with ID: {competitionId}", competitionId);

        StartFootballTournamentPlayoffStageCommand command = new StartFootballTournamentPlayoffStageCommand(competitionId, generateBracket);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Tournament playoff stage started successfully", "Failed to start tournament playoff stage");
    }

    /// <summary>
    /// Sets what a match of the tournament needs before it can start. Can be changed while the
    /// tournament is running.
    /// </summary>
    /// <param name="competitionId">Tournament ID</param>
    /// <param name="request">Start requirements</param>
    [HttpPut("{competitionId:guid}/start-requirements")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> SetStartRequirements(
        Guid competitionId,
        [FromBody] TournamentStartRequirementsRequest request)
    {
        Result<FootballTournamentDto> result = await _mediator.Send(
            new SetFootballTournamentStartRequirementsCommand(competitionId, request.RequireOfficials, request.RequireLineup));

        return HandleResult(result, "Match start requirements updated successfully", "Failed to update match start requirements");
    }

    /// <summary>
    /// Adds a playoff or placement match to the tournament by hand.
    /// </summary>
    /// <param name="competitionId">Tournament ID</param>
    /// <param name="request">Playoff match details</param>
    [HttpPost("{competitionId:guid}/playoff-matches")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> CreatePlayoffMatch(
        Guid competitionId,
        [FromBody] TournamentPlayoffMatchRequest<FootballPlayoffRound, FootballPlayoffSlot> request)
    {
        Result<FootballMatchDto> result = await _mediator.Send(
            new CreateFootballTournamentPlayoffMatchCommand(competitionId, ToPlayoffMatchInput(request)));

        return HandleResult(result, "Playoff match created successfully", "Failed to create playoff match");
    }

    /// <summary>
    /// Changes a playoff or placement match that has not started.
    /// </summary>
    /// <param name="competitionId">Tournament ID</param>
    /// <param name="matchId">Match ID</param>
    /// <param name="request">Playoff match details</param>
    [HttpPut("{competitionId:guid}/playoff-matches/{matchId:guid}")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> UpdatePlayoffMatch(
        Guid competitionId,
        Guid matchId,
        [FromBody] TournamentPlayoffMatchRequest<FootballPlayoffRound, FootballPlayoffSlot> request)
    {
        Result<FootballMatchDto> result = await _mediator.Send(
            new UpdateFootballTournamentPlayoffMatchCommand(competitionId, matchId, ToPlayoffMatchInput(request)));

        return HandleResult(result, "Playoff match updated successfully", "Failed to update playoff match");
    }

    /// <summary>
    /// Turns a group match into a playoff or placement match. The match leaves its group and the
    /// group standings; a played match keeps its result.
    /// </summary>
    /// <param name="competitionId">Tournament ID</param>
    /// <param name="matchId">Match ID</param>
    /// <param name="request">Round, order, placing and label</param>
    /// <returns>The converted match</returns>
    [HttpPost("{competitionId:guid}/playoff-matches/{matchId:guid}/convert")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FootballMatchDto>>> ConvertToPlayoffMatch(
        Guid competitionId,
        Guid matchId,
        [FromBody] ConvertToPlayoffMatchRequest<FootballPlayoffRound> request)
    {
        Result<FootballMatchDto> result = await _mediator.Send(
            new ConvertFootballMatchToPlayoffMatchCommand(competitionId, matchId, request.Round, request.Order, request.PlacementPosition, request.Label));

        return HandleResult(result, "Match converted to a playoff match", "Failed to convert the match");
    }

    private static FootballPlayoffMatchInput ToPlayoffMatchInput(
        TournamentPlayoffMatchRequest<FootballPlayoffRound, FootballPlayoffSlot> request) =>
        new FootballPlayoffMatchInput(
            request.Round,
            request.Order,
            request.HomeTeamId,
            request.AwayTeamId,
            request.ScheduledDateTime,
            request.Venue,
            request.NextMatchId,
            request.NextMatchSlot,
            request.PlacementPosition,
            request.Label);

    /// <summary>
    /// Get tournament playoff bracket
    /// </summary>
    [HttpGet("{competitionId:guid}/playoff-bracket")]
    [ProducesResponseType(typeof(ApiResponse<FootballPlayoffBracketDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballPlayoffBracketDto>>> GetTournamentPlayoffBracket(Guid competitionId)
    {
        _logger.LogInformation("Getting playoff bracket for tournament: {competitionId}", competitionId);

        GetFootballTournamentPlayoffBracketQuery query = new GetFootballTournamentPlayoffBracketQuery(competitionId);
        Result<FootballPlayoffBracketDto> result = await _mediator.Send(query);

        return HandleResult(result, "Tournament playoff bracket retrieved successfully", "Failed to retrieve tournament playoff bracket");
    }

    /// <summary>
    /// Complete tournament
    /// </summary>
    [HttpPost("{competitionId:guid}/complete")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> CompleteTournament(Guid competitionId)
    {
        _logger.LogInformation("Completing football tournament with ID: {competitionId}", competitionId);

        CompleteFootballTournamentCommand command = new CompleteFootballTournamentCommand(competitionId);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Football tournament completed successfully", "Failed to complete football tournament");
    }

    /// <summary>
    /// Cancel tournament
    /// </summary>
    [HttpPost("{competitionId:guid}/cancel")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> CancelTournament(Guid competitionId)
    {
        _logger.LogInformation("Cancelling football tournament with ID: {competitionId}", competitionId);

        CancelFootballTournamentCommand command = new CancelFootballTournamentCommand(competitionId);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Football tournament cancelled successfully", "Failed to cancel football tournament");
    }

    /// <summary>
    /// Add group to tournament
    /// </summary>
    [HttpPost("{competitionId:guid}/groups")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> AddGroupToTournament(Guid competitionId, [FromBody] AddGroupToTournamentRequest request)
    {
        _logger.LogInformation(
            "Adding group '{groupName}' to football tournament with ID: {competitionId}",
            SanitizeForLog(request.GroupName),
            competitionId);

        AddFootballGroupToTournamentCommand command = new AddFootballGroupToTournamentCommand(competitionId, request.GroupName);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Group added to tournament successfully", "Failed to add group to tournament");
    }

    /// <summary>
    /// Remove group from tournament
    /// </summary>
    [HttpDelete("{competitionId:guid}/groups/{groupId:guid}")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> RemoveGroupFromTournament(Guid competitionId, Guid groupId)
    {
        _logger.LogInformation("Removing group {groupId} from football tournament with ID: {competitionId}", groupId, competitionId);

        RemoveFootballGroupFromTournamentCommand command = new RemoveFootballGroupFromTournamentCommand(competitionId, groupId);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Group removed from tournament successfully", "Failed to remove group from tournament");
    }

    /// <summary>
    /// Add team to tournament group
    /// </summary>
    [HttpPost("{competitionId:guid}/groups/{groupId:guid}/teams")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> AddTeamToTournamentGroup(Guid competitionId, Guid groupId, [FromBody] AddTeamToTournamentGroupRequest request)
    {
        _logger.LogInformation("Adding team {teamId} to group {groupId} in tournament {competitionId}", request.TeamId, groupId, competitionId);

        AddFootballTeamToTournamentGroupCommand command = new AddFootballTeamToTournamentGroupCommand(competitionId, groupId, request.TeamId, request.RosterMode);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Team added to tournament group successfully", "Failed to add team to tournament group");
    }

    /// <summary>
    /// Remove team from tournament group
    /// </summary>
    [HttpDelete("{competitionId:guid}/groups/{groupId:guid}/teams/{teamId:guid}")]
    [Authorize(Roles = AuthRoles.AdminOnly)]
    [ProducesResponseType(typeof(ApiResponse<FootballTournamentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<FootballTournamentDto>>> RemoveTeamFromTournamentGroup(Guid competitionId, Guid groupId, Guid teamId)
    {
        _logger.LogInformation("Removing team {teamId} from group {groupId} in tournament {competitionId}", teamId, groupId, competitionId);

        RemoveFootballTeamFromTournamentGroupCommand command = new RemoveFootballTeamFromTournamentGroupCommand(competitionId, groupId, teamId);
        Result<FootballTournamentDto> result = await _mediator.Send(command);

        return HandleResult(result, "Team removed from tournament group successfully", "Failed to remove team from tournament group");
    }
}
