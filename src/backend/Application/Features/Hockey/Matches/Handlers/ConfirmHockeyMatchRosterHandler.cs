using Application.Common;
using Application.Features.Hockey.Matches.Commands;
using Application.Features.Hockey.Matches.DTOs;
using Application.Features.Hockey.Matches.Mappings;
using Domain.Entities.Hockey.Matches;
using Domain.Repositories.Hockey;
using Domain.ValueObjects.Hockey.Rules;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Hockey.Matches.Handlers;

/// <summary>
/// Handles setting and confirming a match-side roster. A lineup corrected after the match
/// has finished triggers a statistics recalculation so games played and goalie records follow it.
/// </summary>
public class ConfirmHockeyMatchRosterHandler
    : IRequestHandler<ConfirmHockeyMatchRosterCommand, Result<HockeyMatchDto>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly IHockeyTeamRepository _teamRepository;
    private readonly IHockeyCompetitionRepository _competitionRepository;
    private readonly IHockeyUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;
    private readonly ILogger<ConfirmHockeyMatchRosterHandler> _logger;

    public ConfirmHockeyMatchRosterHandler(
        IHockeyMatchRepository matchRepository,
        IHockeyTeamRepository teamRepository,
        IHockeyCompetitionRepository competitionRepository,
        IHockeyUnitOfWork unitOfWork,
        IMediator mediator,
        ILogger<ConfirmHockeyMatchRosterHandler> logger)
    {
        _matchRepository = matchRepository;
        _teamRepository = teamRepository;
        _competitionRepository = competitionRepository;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Result<HockeyMatchDto>> Handle(
        ConfirmHockeyMatchRosterCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            HockeyMatch? match = await _matchRepository.GetByIdAsync(request.MatchId);
            if (match is null)
            {
                return Result<HockeyMatchDto>.NotFound("HockeyMatch", request.MatchId);
            }

            Result<HockeyRosterRules> rules = await HockeyMatchRosterSupport.GetRosterRulesAsync(match, _competitionRepository);
            if (!rules.IsSuccess)
            {
                return Result<HockeyMatchDto>.NotFound("HockeyCompetition", match.CompetitionId!.Value);
            }

            Result<HockeyMatchDto>? failure = await HockeyMatchRosterSupport.ApplySideAsync(
                match,
                request.MatchTeamId,
                request.TeamPlayerIds,
                request.GoalieTeamPlayerId,
                request.Source,
                request.ConfirmedByUserId,
                rules.Data!,
                _teamRepository,
                setActiveGoalie: false);
            if (failure is not null)
            {
                return failure;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Confirmed roster for match team {MatchTeamId} on match {MatchId}",
                request.MatchTeamId,
                request.MatchId);

            Result<HockeyMatchDto> result = Result<HockeyMatchDto>.Success(HockeyMatchMapper.ToDto(match));
            await HockeyMatchHandlerSupport.RecalculateStatisticsIfFinishedAsync(_mediator, _logger, result, cancellationToken);
            return result;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Domain rejected ConfirmRoster for match {MatchId}", request.MatchId);
            return Result<HockeyMatchDto>.Failure(ex.Message, ex.Flatten());
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid ConfirmRoster for match {MatchId}", request.MatchId);
            return Result<HockeyMatchDto>.Failure(ex.Message, ex.Flatten());
        }
    }
}
