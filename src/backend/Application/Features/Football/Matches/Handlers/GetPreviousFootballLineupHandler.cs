using Application.Common;
using Application.Features.Common.Shared.DTOs;
using Application.Features.Football.Matches.Queries;
using Domain.Entities.Football.Matches;
using Domain.Repositories.Football;
using MediatR;

namespace Application.Features.Football.Matches.Handlers;

public class GetPreviousFootballLineupHandler
    : IRequestHandler<GetPreviousFootballLineupQuery, Result<PreviousLineupDto>>
{
    private readonly IFootballMatchRepository _matchRepository;

    public GetPreviousFootballLineupHandler(IFootballMatchRepository matchRepository)
    {
        _matchRepository = matchRepository;
    }

    public async Task<Result<PreviousLineupDto>> Handle(
        GetPreviousFootballLineupQuery request,
        CancellationToken cancellationToken)
    {
        FootballMatch? match = await _matchRepository.GetByIdAsync(request.MatchId);
        if (match is null)
        {
            return Result<PreviousLineupDto>.NotFound("FootballMatch", request.MatchId);
        }

        if (match.HomeTeamId != request.TeamId && match.AwayTeamId != request.TeamId)
        {
            return Result<PreviousLineupDto>.Failure("Team is not participating in this match.");
        }

        FootballMatch? source = await _matchRepository.GetPreviousWithLineupAsync(
            request.TeamId, match.Id, match.ScheduledDateTime, cancellationToken);
        if (source is null)
        {
            return Result<PreviousLineupDto>.Success(PreviousLineupDto.Empty);
        }

        List<PreviousLineupPlayerDto> players = source.Lineup
            .Where(player => player.TeamId == request.TeamId)
            .Select(player => new PreviousLineupPlayerDto(
                player.PlayerId, player.Position.ToString(), player.IsOnField))
            .ToList();

        return Result<PreviousLineupDto>.Success(new PreviousLineupDto(
            source.Id, source.ScheduledDateTime, null, players));
    }
}
