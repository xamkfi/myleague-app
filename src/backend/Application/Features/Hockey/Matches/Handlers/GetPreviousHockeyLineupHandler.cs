using Application.Common;
using Application.Features.Common.Shared.DTOs;
using Application.Features.Hockey.Matches.Queries;
using Domain.Entities.Hockey.Matches;
using Domain.Entities.Hockey.Teams;
using Domain.Repositories.Hockey;
using MediatR;

namespace Application.Features.Hockey.Matches.Handlers;

public class GetPreviousHockeyLineupHandler
    : IRequestHandler<GetPreviousHockeyLineupQuery, Result<PreviousLineupDto>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly IHockeyTeamRepository _teamRepository;

    public GetPreviousHockeyLineupHandler(
        IHockeyMatchRepository matchRepository,
        IHockeyTeamRepository teamRepository)
    {
        _matchRepository = matchRepository;
        _teamRepository = teamRepository;
    }

    public async Task<Result<PreviousLineupDto>> Handle(
        GetPreviousHockeyLineupQuery request,
        CancellationToken cancellationToken)
    {
        HockeyMatch? match = await _matchRepository.GetByIdAsync(request.MatchId);
        if (match is null)
        {
            return Result<PreviousLineupDto>.NotFound("HockeyMatch", request.MatchId);
        }

        if (!match.MatchTeams.Any(side => side.TeamId == request.TeamId))
        {
            return Result<PreviousLineupDto>.Failure("Team is not participating in this match.");
        }

        HockeyMatch? source = await _matchRepository.GetPreviousWithLineupAsync(
            request.TeamId, match.Id, match.ScheduledStartTime, cancellationToken);
        HockeyTeam? team = await _teamRepository.GetByIdAsync(request.TeamId);
        HockeyMatchTeam? sourceSide = source?.MatchTeams.FirstOrDefault(side => side.TeamId == request.TeamId);
        if (source is null || team is null || sourceSide?.PlayerSelection is null)
        {
            return Result<PreviousLineupDto>.Success(PreviousLineupDto.Empty);
        }

        // Roster rows are per competition, so the lineup is returned as career player ids.
        Dictionary<Guid, Guid> playerIdByTeamPlayerId = team.Roster.ToDictionary(row => row.Id, row => row.PlayerId);
        List<PreviousLineupPlayerDto> players = new();
        Guid? goaliePlayerId = null;
        foreach (HockeyMatchActivePlayer active in sourceSide.PlayerSelection.ActivePlayers.Where(p => p.IsActive))
        {
            if (!playerIdByTeamPlayerId.TryGetValue(active.TeamPlayerId, out Guid playerId))
            {
                continue;
            }

            players.Add(new PreviousLineupPlayerDto(playerId, active.Position.ToString()));
            bool isStartingGoalie = sourceSide.ActiveGoalieMatchPlayerId == active.Id;
            if (isStartingGoalie || (goaliePlayerId is null && active.IsGoalie))
            {
                goaliePlayerId = playerId;
            }
        }

        return Result<PreviousLineupDto>.Success(new PreviousLineupDto(
            source.Id, source.ScheduledStartTime, goaliePlayerId, players));
    }
}
