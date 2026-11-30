using Application.Common;
using Application.Features.Hockey.Tournaments.DTOs;
using Application.Features.Hockey.Tournaments.Queries;
using Domain.Entities.Hockey.Competitions;
using Domain.Entities.Hockey.Matches;
using Domain.Entities.Hockey.Teams;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using Domain.Repositories.Hockey;
using MediatR;

namespace Application.Features.Hockey.Tournaments.Handlers;

/// <summary>
/// Builds the bracket view of a hockey tournament from its single-game playoff and placement
/// matches. Best-of series matches are left out; they have their own view.
/// </summary>
public class GetHockeyTournamentPlayoffBracketHandler : IRequestHandler<GetHockeyTournamentPlayoffBracketQuery, Result<HockeyPlayoffBracketDto>>
{
    private static readonly HockeyPlayoffRound[] RoundOrder =
    {
        HockeyPlayoffRound.Qualification,
        HockeyPlayoffRound.RoundOf16,
        HockeyPlayoffRound.QuarterFinal,
        HockeyPlayoffRound.SemiFinal,
        HockeyPlayoffRound.BronzeGame,
        HockeyPlayoffRound.Final,
        HockeyPlayoffRound.PlacementGame
    };

    private readonly IHockeyCompetitionRepository _competitionRepository;
    private readonly IHockeyTeamRepository _teamRepository;

    public GetHockeyTournamentPlayoffBracketHandler(
        IHockeyCompetitionRepository competitionRepository,
        IHockeyTeamRepository teamRepository)
    {
        _competitionRepository = competitionRepository;
        _teamRepository = teamRepository;
    }

    public async Task<Result<HockeyPlayoffBracketDto>> Handle(GetHockeyTournamentPlayoffBracketQuery request, CancellationToken cancellationToken)
    {
        HockeyTournament? tournament = await _competitionRepository.GetTournamentByIdAsync(request.TournamentId);
        if (tournament is null)
        {
            return Result<HockeyPlayoffBracketDto>.NotFound("HockeyTournament", request.TournamentId);
        }

        List<HockeyMatch> playoffMatches = tournament.Matches
            .Where(match => match.PlayoffRound is not null && match.PlayoffSeriesId is null)
            .ToList();

        Dictionary<(Guid MatchId, HockeyTeamSlot Slot), bool> feederResolved = new();
        foreach (HockeyMatch match in playoffMatches.Where(match => match.NextMatchId.HasValue && match.NextMatchSlot.HasValue))
        {
            feederResolved[(match.NextMatchId!.Value, match.NextMatchSlot!.Value)] =
                match.Status is HockeyMatchStatus.Finished or HockeyMatchStatus.Forfeit;
        }

        Dictionary<Guid, HockeyTeam> teams = new();
        foreach (Guid teamId in playoffMatches
            .SelectMany(match => new[] { match.HomeTeamId, match.AwayTeamId })
            .OfType<Guid>()
            .Distinct())
        {
            HockeyTeam? team = await _teamRepository.GetByIdAsync(teamId);
            if (team is not null)
            {
                teams[teamId] = team;
            }
        }

        HockeyPlayoffTeamDto? ToTeamDto(Guid? teamId) =>
            teamId is Guid id && teams.TryGetValue(id, out HockeyTeam? team)
                ? new HockeyPlayoffTeamDto(team.Id, team.Name, team.LogoUrl?.ToString())
                : null;

        List<HockeyPlayoffRoundDto> rounds = new();
        foreach (HockeyPlayoffRound round in RoundOrder)
        {
            List<HockeyPlayoffMatchDto> matches = playoffMatches
                .Where(match => match.PlayoffRound == round)
                .OrderBy(match => match.PlacementPosition ?? 0)
                .ThenBy(match => match.PlayoffMatchOrder ?? 0)
                .Select(match => new HockeyPlayoffMatchDto(
                    match.Id,
                    match.PlayoffMatchOrder ?? 0,
                    match.Status.ToString(),
                    match.ScheduledStartTime,
                    match.Venue,
                    match.HomeScore,
                    match.AwayScore,
                    ToTeamDto(match.HomeTeamId),
                    ToTeamDto(match.AwayTeamId),
                    !feederResolved.TryGetValue((match.Id, HockeyTeamSlot.Home), out bool homeResolved) || homeResolved,
                    !feederResolved.TryGetValue((match.Id, HockeyTeamSlot.Away), out bool awayResolved) || awayResolved,
                    match.NextMatchId,
                    match.NextMatchSlot?.ToString(),
                    match.PlacementPosition,
                    match.PlayoffLabel))
                .ToList();
            if (matches.Count > 0)
            {
                rounds.Add(new HockeyPlayoffRoundDto(round.ToString(), matches));
            }
        }

        HockeyMatch? final = playoffMatches.FirstOrDefault(match => match.PlayoffRound == HockeyPlayoffRound.Final);
        HockeyPlayoffTeamDto? champion = final is { Status: HockeyMatchStatus.Finished } && final.HomeScore != final.AwayScore
            ? ToTeamDto(final.HomeScore > final.AwayScore ? final.HomeTeamId : final.AwayTeamId)
            : null;

        return Result<HockeyPlayoffBracketDto>.Success(new HockeyPlayoffBracketDto(
            tournament.Id,
            tournament.CurrentStage.ToString(),
            tournament.TournamentRules.HasBronzeGame,
            champion,
            rounds));
    }
}
