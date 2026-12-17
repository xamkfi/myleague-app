using Application.Common;
using Application.Features.Common.Shared.DTOs;
using Application.Features.Floorball.Matches.Queries;
using Domain.Entities.Floorball.Matches;
using Domain.Repositories.Floorball;
using MediatR;

namespace Application.Features.Floorball.Matches.Handlers;

public class GetPreviousFloorballLineupHandler
    : IRequestHandler<GetPreviousFloorballLineupQuery, Result<PreviousLineupDto>>
{
    private readonly IFloorballMatchRepository _matchRepository;

    public GetPreviousFloorballLineupHandler(IFloorballMatchRepository matchRepository)
    {
        _matchRepository = matchRepository;
    }

    public async Task<Result<PreviousLineupDto>> Handle(
        GetPreviousFloorballLineupQuery request,
        CancellationToken cancellationToken)
    {
        FloorballMatch? match = await _matchRepository.GetByIdAsync(request.MatchId);
        if (match is null)
        {
            return Result<PreviousLineupDto>.NotFound("FloorballMatch", request.MatchId);
        }

        if (match.HomeTeamId != request.TeamId && match.AwayTeamId != request.TeamId)
        {
            return Result<PreviousLineupDto>.Failure("Team is not participating in this match.");
        }

        FloorballMatch? source = await _matchRepository.GetPreviousWithLineupAsync(
            request.TeamId, match.Id, match.ScheduledDateTime, cancellationToken);
        if (source is null)
        {
            return Result<PreviousLineupDto>.Success(PreviousLineupDto.Empty);
        }

        List<PreviousLineupPlayerDto> players = source.ActivePlayers
            .Where(player => player.TeamId == request.TeamId)
            .Select(player => new PreviousLineupPlayerDto(player.PlayerId, player.Position.ToString()))
            .ToList();

        return Result<PreviousLineupDto>.Success(new PreviousLineupDto(
            source.Id, source.ScheduledDateTime, source.GetActiveGoalieId(request.TeamId), players));
    }
}
