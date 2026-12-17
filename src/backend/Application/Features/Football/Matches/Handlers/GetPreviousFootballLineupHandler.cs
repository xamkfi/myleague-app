using Application.Common;
using Application.Features.Common.Shared.DTOs;
using Application.Features.Football.Matches.Queries;
using Domain.Entities.Football.Matches;
using Domain.Repositories.Football;
using Domain.Entities.Football.Teams;
using Domain.Repositories.Common;
using MediatR;

namespace Application.Features.Football.Matches.Handlers;

public class GetPreviousFootballLineupHandler
    : IRequestHandler<GetPreviousFootballLineupQuery, Result<PreviousLineupDto>>
{
    private readonly IFootballMatchRepository _matchRepository;
    private readonly IFootballPlayerRepository _playerRepository;
    private readonly IPersonRepository _personRepository;

    public GetPreviousFootballLineupHandler(
        IFootballMatchRepository matchRepository,
        IFootballPlayerRepository playerRepository,
        IPersonRepository personRepository)
    {
        _matchRepository = matchRepository;
        _playerRepository = playerRepository;
        _personRepository = personRepository;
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

        List<FootballMatchLineupPlayer> lineup = source.Lineup
            .Where(player => player.TeamId == request.TeamId)
            .ToList();
        Dictionary<Guid, FootballPlayer> careers = await _playerRepository.GetByIdsAsync(
            lineup.Select(player => player.PlayerId), cancellationToken);
        Dictionary<Guid, string> names = await PreviousLineupNames.ResolveAsync(
            careers.ToDictionary(pair => pair.Key, pair => pair.Value.PersonId), _personRepository);

        List<PreviousLineupPlayerDto> players = lineup
            .Select(player => new PreviousLineupPlayerDto(
                player.PlayerId,
                names.GetValueOrDefault(player.PlayerId, string.Empty),
                player.Position.ToString(),
                player.IsOnField))
            .ToList();

        return Result<PreviousLineupDto>.Success(new PreviousLineupDto(
            source.Id, source.ScheduledDateTime, null, null, players));
    }
}
