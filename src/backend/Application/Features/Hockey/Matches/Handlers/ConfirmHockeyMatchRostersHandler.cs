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
/// Confirms several match-side rosters in one save, so a rejected side leaves the others unchanged.
/// </summary>
public class ConfirmHockeyMatchRostersHandler
    : IRequestHandler<ConfirmHockeyMatchRostersCommand, Result<HockeyMatchDto>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly IHockeyTeamRepository _teamRepository;
    private readonly IHockeyCompetitionRepository _competitionRepository;
    private readonly IHockeyUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;
    private readonly ILogger<ConfirmHockeyMatchRostersHandler> _logger;

    public ConfirmHockeyMatchRostersHandler(
        IHockeyMatchRepository matchRepository,
        IHockeyTeamRepository teamRepository,
        IHockeyCompetitionRepository competitionRepository,
        IHockeyUnitOfWork unitOfWork,
        IMediator mediator,
        ILogger<ConfirmHockeyMatchRostersHandler> logger)
    {
        _matchRepository = matchRepository;
        _teamRepository = teamRepository;
        _competitionRepository = competitionRepository;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Result<HockeyMatchDto>> Handle(
        ConfirmHockeyMatchRostersCommand request,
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

            // Nothing is saved until every side has passed, so a rejected side keeps the others as they were.
            foreach (HockeyMatchRosterSide side in request.Sides)
            {
                Result<HockeyMatchDto>? failure = await HockeyMatchRosterSupport.ApplySideAsync(
                    match,
                    side.MatchTeamId,
                    side.TeamPlayerIds,
                    side.GoalieTeamPlayerId,
                    request.Source,
                    request.ConfirmedByUserId,
                    rules.Data!,
                    _teamRepository,
                    setActiveGoalie: true);
                if (failure is not null)
                {
                    return failure;
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Confirmed {SideCount} roster(s) on match {MatchId}",
                request.Sides.Count,
                request.MatchId);

            Result<HockeyMatchDto> result = Result<HockeyMatchDto>.Success(HockeyMatchMapper.ToDto(match));
            await HockeyMatchHandlerSupport.RecalculateStatisticsIfFinishedAsync(_mediator, _logger, result, cancellationToken);
            return result;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Domain rejected ConfirmRosters for match {MatchId}", request.MatchId);
            return Result<HockeyMatchDto>.Failure(ex.Message, ex.Flatten());
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid ConfirmRosters for match {MatchId}", request.MatchId);
            return Result<HockeyMatchDto>.Failure(ex.Message, ex.Flatten());
        }
    }
}
