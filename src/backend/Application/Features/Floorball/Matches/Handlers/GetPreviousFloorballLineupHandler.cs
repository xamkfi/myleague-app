using Application.Common;
using Application.Features.Common.Shared.DTOs;
using Application.Features.Floorball.Matches.Queries;
using Domain.Entities.Floorball.Matches;
using Domain.Repositories.Floorball;
using Domain.Entities.Floorball.Teams;
using Domain.Repositories.Common;
using MediatR;

namespace Application.Features.Floorball.Matches.Handlers;

public class GetPreviousFloorballLineupHandler
    : IRequestHandler<GetPreviousFloorballLineupQuery, Result<PreviousLineupDto>>
{
    private readonly IFloorballMatchRepository _matchRepository;
    private readonly IFloorballPlayerRepository _playerRepository;
    private readonly IPersonRepository _personRepository;

    public GetPreviousFloorballLineupHandler(
        IFloorballMatchRepository matchRepository,
        IFloorballPlayerRepository playerRepository,
        IPersonRepository personRepository)
    {
        _matchRepository = matchRepository;
        _playerRepository = playerRepository;
        _personRepository = personRepository;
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

        List<FloorballMatchActivePlayer> active = source.ActivePlayers
            .Where(player => player.TeamId == request.TeamId)
            .ToList();
        Guid? goalieId = source.GetActiveGoalieId(request.TeamId);
        List<Guid> playerIds = active.Select(player => player.PlayerId).ToList();
        if (goalieId.HasValue)
        {
            playerIds.Add(goalieId.Value);
        }

        Dictionary<Guid, FloorballPlayer> careers = await _playerRepository.GetByIdsAsync(playerIds, cancellationToken);
        Dictionary<Guid, string> names = await PreviousLineupNames.ResolveAsync(
            careers.ToDictionary(pair => pair.Key, pair => pair.Value.PersonId), _personRepository);

        List<PreviousLineupPlayerDto> players = active
            .Select(player => new PreviousLineupPlayerDto(
                player.PlayerId, names.GetValueOrDefault(player.PlayerId, string.Empty), player.Position.ToString()))
            .ToList();
        string? goalieName = goalieId.HasValue ? names.GetValueOrDefault(goalieId.Value) : null;

        return Result<PreviousLineupDto>.Success(new PreviousLineupDto(
            source.Id, source.ScheduledDateTime, goalieId, goalieName, players));
    }
}
