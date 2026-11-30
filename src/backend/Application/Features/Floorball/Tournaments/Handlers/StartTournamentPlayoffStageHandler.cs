using Application.Common;
using Application.Features.Floorball.Tournaments.Commands;
using Application.Features.Floorball.Tournaments.DTOs;
using Application.Features.Floorball.Tournaments.Mappings;
using Application.Features.Floorball.Tournaments.Services;
using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Matches.Events;
using Domain.Entities.Floorball.Officials;
using Domain.Entities.Floorball.Statistics;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Floorball;
using Domain.Repositories.Floorball;
using Domain.ValueObjects.Floorball;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Floorball.Tournaments.Handlers;

/// <summary>
/// Handler for starting the playoff stage of a tournament.
///
/// Responsibilities:
///  1. Move the tournament from <see cref="FloorballTournamentStatus.GroupStage"/> to <see cref="FloorballTournamentStatus.PlayoffStage"/>.
///  2. Compute group standings using <see cref="TournamentStandingsCalculator"/> (same logic as the public standings table).
///  3. Build a cross-group seeded bracket using <see cref="PlayoffBracketBuilder"/>.
///  4. Persist the round-1 + downstream playoff matches with playoff-specific rules and forward references
///     (so the completion handler can advance winners automatically).
///
/// Idempotency:
///  - If the tournament is already in PlayoffStage and at least one playoff match exists, the existing
///    structure is returned (no duplicates created, no error).
/// </summary>
public class StartTournamentPlayoffStageHandler : IRequestHandler<StartFloorballTournamentPlayoffStageCommand, Result<FloorballTournamentDto>>
{
    private readonly IFloorballTournamentRepository _tournamentRepository;
    private readonly IFloorballMatchRepository _matchRepository;
    private readonly IFloorballTeamRepository _teamRepository;
    private readonly IFloorballUnitOfWork _unitOfWork;
    private readonly ILogger<StartTournamentPlayoffStageHandler> _logger;

    public StartTournamentPlayoffStageHandler(
        IFloorballTournamentRepository tournamentRepository,
        IFloorballMatchRepository matchRepository,
        IFloorballTeamRepository teamRepository,
        IFloorballUnitOfWork unitOfWork,
        ILogger<StartTournamentPlayoffStageHandler> logger)
    {
        _tournamentRepository = tournamentRepository;
        _matchRepository = matchRepository;
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<FloorballTournamentDto>> Handle(StartFloorballTournamentPlayoffStageCommand request, CancellationToken cancellationToken)
    {
        try
        {
            FloorballTournament? tournament = await _tournamentRepository.GetByIdWithGroupsAsync(request.CompetitionId, cancellationToken);
            if (tournament == null)
            {
                _logger.LogWarning("Tournament not found with ID: {TournamentId}", request.CompetitionId);
                return Result<FloorballTournamentDto>.NotFound("FloorballTournament", request.CompetitionId);
            }

            // Pull all matches (group + any existing playoff) for this tournament.
            IEnumerable<FloorballMatch> tournamentMatches = await _matchRepository.GetByCompetitionIdAsync(request.CompetitionId);
            List<FloorballMatch> matchList = tournamentMatches.ToList();

            // Idempotency: bracket already generated -> no-op, return current state. Placement
            // games added by hand do not count as a bracket.
            bool hasPlayoffMatches = matchList.Any(m => m.IsChampionshipBracketMatch);
            if (tournament.TournamentStatus == FloorballTournamentStatus.PlayoffStage && hasPlayoffMatches)
            {
                _logger.LogInformation("Playoff stage already started for tournament {TournamentId}, returning existing bracket", request.CompetitionId);
                return Result<FloorballTournamentDto>.Success(FloorballTournamentMapper.ToDto(tournament));
            }

            // Manual playoffs: only flip the status. The admin adds the matches by hand.
            if (!request.GenerateBracket || hasPlayoffMatches)
            {
                if (tournament.TournamentStatus == FloorballTournamentStatus.GroupStage)
                {
                    tournament.StartPlayoffStage();
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }
                return Result<FloorballTournamentDto>.Success(FloorballTournamentMapper.ToDto(tournament));
            }

            // Validate readiness (rules + completion + supported size).
            PlayoffBracketReadiness.Outcome readiness = PlayoffBracketReadiness.Evaluate(tournament, matchList);
            if (!readiness.IsReady)
            {
                _logger.LogWarning("Cannot start playoff stage for tournament {TournamentId}: {Error}", request.CompetitionId, readiness.Error);
                return Result<FloorballTournamentDto>.Failure(readiness.Error ?? "Cannot start playoff stage.");
            }

            // Compute group standings and pick the top-N qualifying teams from each group.
            int teamsAdvancing = tournament.TournamentRules.TeamsAdvancingPerGroup;
            List<FloorballTournamentGroup> orderedGroups = tournament.Groups.OrderBy(g => g.Order).ToList();

            List<IReadOnlyList<FloorballTeam>> groupRankings = new List<IReadOnlyList<FloorballTeam>>();
            foreach (FloorballTournamentGroup group in orderedGroups)
            {
                IEnumerable<FloorballMatch> groupCompleted = matchList.Where(m =>
                    m.TournamentGroupId == group.Id && m.Status == FloorballMatchStatus.Completed);

                List<TournamentStandingsCalculator.StandingsRow> rows =
                    TournamentStandingsCalculator.Compute(group, groupCompleted);

                // Resolve each ranked row back into a FloorballTeam entity (the rows have ids only).
                List<FloorballTeam> rankedTeams = new List<FloorballTeam>();
                foreach (TournamentStandingsCalculator.StandingsRow row in rows.Take(teamsAdvancing))
                {
                    FloorballTeam? team = await _teamRepository.GetByIdAsync(row.TeamId);
                    if (team == null)
                    {
                        return Result<FloorballTournamentDto>.Failure(
                            $"Cannot start playoff stage: team {row.TeamId} not found while computing standings for group '{group.Name}'.");
                    }
                    rankedTeams.Add(team);
                }
                groupRankings.Add(rankedTeams);
            }

            // Build seeds (cross-group order: A1, B1, A2, B2, ...).
            IReadOnlyList<PlayoffBracketBuilder.Seed> seeds =
                PlayoffBracketBuilder.BuildSeedList(groupRankings, teamsAdvancing);

            int expectedSeedCount = orderedGroups.Sum(g => Math.Min(teamsAdvancing, g.Teams.Count));
            if (seeds.Count < expectedSeedCount)
            {
                return Result<FloorballTournamentDto>.Failure(
                    $"Cannot start playoff stage: not enough completed teams to fill the bracket (expected {expectedSeedCount}, got {seeds.Count}).");
            }

            IReadOnlyList<PlayoffBracketBuilder.PlannedMatch> plannedMatches =
                PlayoffBracketBuilder.Build(seeds, tournament.TournamentRules.HasThirdPlaceMatch);

            // Schedule rounds: spread them across the days following the tournament end (or now if past).
            // Used only as the fallback when no pre-defined slot exists for a given (round, order).
            DateTime baseDate = (tournament.EndDate < DateTime.UtcNow ? DateTime.UtcNow : tournament.EndDate)
                .ToUniversalTime()
                .Date
                .AddDays(1)
                .AddHours(16); // 16:00 UTC
            // Give every round its own day. Same-round matches share the day with 2 hour offsets.
            Dictionary<FloorballPlayoffRound, int> roundDayOffsets = new Dictionary<FloorballPlayoffRound, int>
            {
                { FloorballPlayoffRound.QuarterFinal, 0 },
                { FloorballPlayoffRound.SemiFinal, 1 },
                { FloorballPlayoffRound.ThirdPlaceMatch, 2 },
                { FloorballPlayoffRound.Final, 2 },
                { FloorballPlayoffRound.PlacementGame, 2 }
            };

            // Index any pre-defined playoff slots saved on the tournament (set via the import or
            // tournament edit form). Lookups are by (round, order) which is the same identity the
            // bracket builder uses for planned matches.
            Dictionary<(FloorballPlayoffRound Round, int Order), PlayoffScheduleSlot> scheduleSlots =
                tournament.PlayoffSchedule
                    .GroupBy(s => (s.Round, s.Order))
                    // Defensive: ignore duplicates that shouldn't exist (SetPlayoffSchedule blocks them).
                    .ToDictionary(g => g.Key, g => g.First());

            // Pre-populate each planned match's home/away with projected winners (best feeder seed).
            // The frontend renders these as "TBD" if the feeder hasn't been completed yet.
            FillProjectedTeams(plannedMatches);

            FloorballTournament tournamentRef = tournament; // captured for closure clarity
            int sameRoundCounter = 0;
            FloorballPlayoffRound currentRound = FloorballPlayoffRound.None;
            List<FloorballMatch> createdMatches = new List<FloorballMatch>();

            foreach (PlayoffBracketBuilder.PlannedMatch planned in plannedMatches.OrderBy(m => (int)m.Round).ThenBy(m => m.Order))
            {
                if (planned.HomeTeam == null || planned.AwayTeam == null)
                {
                    return Result<FloorballTournamentDto>.Failure(
                        "Internal error while generating playoff bracket: a planned match is missing teams.");
                }

                if (currentRound != planned.Round)
                {
                    currentRound = planned.Round;
                    sameRoundCounter = 0;
                }

                // Prefer the pre-defined slot (admin-controlled, matches the schedule shown to
                // end-users while the group stage was running). Fall back to auto-calculation
                // when no slot was registered for this bracket position.
                DateTime scheduled;
                string? scheduledVenue;
                if (scheduleSlots.TryGetValue((planned.Round, planned.Order), out PlayoffScheduleSlot? slot))
                {
                    scheduled = slot.ScheduledDateTime;
                    scheduledVenue = slot.Venue ?? tournamentRef.Venue;
                }
                else
                {
                    int dayOffset = roundDayOffsets.TryGetValue(planned.Round, out int d) ? d : 0;
                    scheduled = baseDate.AddDays(dayOffset).AddHours(2d * sameRoundCounter);
                    scheduledVenue = tournamentRef.Venue;
                }
                sameRoundCounter++;

                FloorballMatch match = FloorballMatch.CreatePlayoffMatch(
                    planned.Id,
                    tournamentRef,
                    planned.HomeTeam,
                    planned.AwayTeam,
                    scheduled,
                    scheduledVenue,
                    tournamentRef.TournamentRules.PlayoffMatchRules);

                match.SetPlayoffInfo(
                    planned.Round,
                    planned.Order,
                    planned.NextMatchId,
                    planned.NextMatchSlot);

                await _matchRepository.AddAsync(match);
                createdMatches.Add(match);
            }

            _logger.LogInformation("Generated {Count} playoff matches for tournament {TournamentId}",
                createdMatches.Count, request.CompetitionId);

            // If the bracket extends past the tournament's configured EndDate (it almost always does
            // because we schedule rounds after EndDate), push EndDate out so the tournament still
            // qualifies as "active/ongoing" on the public lifecycle view. Use the latest match date
            // as the baseline so the tournament isn't immediately marked past.
            if (createdMatches.Count > 0)
            {
                DateTime latestPlayoffDate = createdMatches.Max(m => m.ScheduledDateTime);
                if (latestPlayoffDate > tournament.EndDate)
                {
                    tournament.UpdateDateRange(tournament.StartDate, latestPlayoffDate);
                }
            }

            // Flip the lifecycle status (no-op for already-PlayoffStage tournaments without bracket).
            if (tournament.TournamentStatus == FloorballTournamentStatus.GroupStage)
            {
                tournament.StartPlayoffStage();
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            FloorballTournamentDto tournamentDto = FloorballTournamentMapper.ToDto(tournament);
            return Result<FloorballTournamentDto>.Success(tournamentDto);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Business rule violation while starting playoff stage for tournament: {TournamentId}", request.CompetitionId);
            return Result<FloorballTournamentDto>.Failure(ex.Message, ex.Flatten());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while starting playoff stage for tournament: {TournamentId}", request.CompetitionId);
            return Result<FloorballTournamentDto>.Failure(
                "An error occurred while starting the tournament playoff stage.",
                ex.Flatten());
        }
    }

    /// <summary>
    /// Walks the planned bracket and fills in teams for matches that don't yet have a HomeTeam/AwayTeam,
    /// using the highest-seeded team from each feeder slot. The actual winner replaces this projection
    /// when the feeder match is completed.
    /// </summary>
    private static void FillProjectedTeams(IReadOnlyList<PlayoffBracketBuilder.PlannedMatch> plannedMatches)
    {
        Dictionary<Guid, PlayoffBracketBuilder.PlannedMatch> byId = plannedMatches.ToDictionary(m => m.Id);

        // Order so feeders are processed before their successors.
        IEnumerable<PlayoffBracketBuilder.PlannedMatch> ordered =
            plannedMatches.OrderBy(m => (int)m.Round).ThenBy(m => m.Order);

        foreach (PlayoffBracketBuilder.PlannedMatch m in ordered)
        {
            // The third-place match starts with the projected semifinal losers (= the away sides).
            if (m.Round == FloorballPlayoffRound.ThirdPlaceMatch)
            {
                List<PlayoffBracketBuilder.PlannedMatch> semifinals = plannedMatches
                    .Where(p => p.Round == FloorballPlayoffRound.SemiFinal)
                    .OrderBy(p => p.Order)
                    .ToList();
                if (semifinals.Count == 2)
                {
                    m.HomeTeam ??= semifinals[0].AwayTeam;
                    m.AwayTeam ??= semifinals[1].AwayTeam;
                }
            }

            // Propagate this match's "winner" projection (= its higher seed = HomeTeam) to its successor.
            if (m.NextMatchId.HasValue && m.NextMatchSlot.HasValue && m.HomeTeam != null && byId.TryGetValue(m.NextMatchId.Value, out PlayoffBracketBuilder.PlannedMatch? nextMatch))
            {
                if (m.NextMatchSlot.Value == FloorballPlayoffSlot.Home)
                {
                    nextMatch.HomeTeam ??= m.HomeTeam;
                }
                else
                {
                    nextMatch.AwayTeam ??= m.HomeTeam;
                }
            }
        }
    }
}
