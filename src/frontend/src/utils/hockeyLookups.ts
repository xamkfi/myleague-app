import { personApi } from '../api/admin/personApi';
import { clubService } from '../api/common/clubService';
import { hockeyPlayerService } from '../api/hockey/hockeyPlayerService';
import { hockeyTeamService } from '../api/hockey/hockeyTeamService';
import { mapWithConcurrency } from './mapWithConcurrency';
import type {
  HockeyMatchDto,
  HockeyMatchEventDto,
  HockeyMatchStatisticsDto,
  HockeyPlayerCompetitionStatisticsDto,
  HockeyPlayerDto,
  HockeyTeamCompetitionStatisticsDto,
  HockeyTeamDto,
} from '../types/hockey/hockeyTypes';

export async function loadPersonNameMap(personIds: string[]): Promise<Map<string, string>> {
  const unique = [...new Set(personIds.filter(Boolean))];
  const entries = await mapWithConcurrency(unique, async (personId) => {
    try {
      const person = await personApi.getById(personId);
      return [personId, person.fullName || `${person.firstName} ${person.lastName}`.trim()] as const;
    } catch {
      return [personId, personId.slice(0, 8)] as const;
    }
  });
  return new Map(entries);
}

export function hockeyPlayerName(player: HockeyPlayerDto): string {
  return `${player.firstName ?? ''} ${player.lastName ?? ''}`.trim();
}

export async function loadHockeyPlayersById(playerIds: string[]): Promise<Array<HockeyPlayerDto | null>> {
  const unique = [...new Set(playerIds.filter(Boolean))];
  return mapWithConcurrency(unique, async (playerId) => {
    try {
      return await hockeyPlayerService.getById(playerId);
    } catch {
      return null;
    }
  });
}

export async function loadClubNameMap(): Promise<Map<string, string>> {
  const clubs = await clubService.getAll();
  return new Map(clubs.map((club) => [club.id, club.name]));
}

export async function loadTeamNameMap(
  teams?: HockeyTeamDto[],
  teamCategory?: string,
): Promise<Map<string, string>> {
  const list = teams ?? (await hockeyTeamService.getAll(teamCategory));
  return new Map(list.map((team) => [team.id, team.name]));
}

export function uniqueHockeyStandingsByTeamId(
  rows: HockeyTeamCompetitionStatisticsDto[],
): HockeyTeamCompetitionStatisticsDto[] {
  const seen = new Set<string>();
  const unique: HockeyTeamCompetitionStatisticsDto[] = [];
  for (const row of rows) {
    if (seen.has(row.teamId)) {
      continue;
    }
    seen.add(row.teamId);
    unique.push(row);
  }
  return unique;
}

export function formatHockeyDateTime(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return iso;
  }
  return date.toLocaleString();
}

export function formatHockeyDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return iso;
  }
  return date.toLocaleDateString();
}

export async function loadHockeyRosterNameMaps(teams: HockeyTeamDto[]): Promise<{
  byPlayerId: Map<string, string>;
  byTeamPlayerId: Map<string, string>;
}> {
  const playerIds = [...new Set(teams.flatMap((team) => team.roster.map((row) => row.playerId)))];
  const profiles = await loadHockeyPlayersById(playerIds);
  const valid = profiles.filter((player) => player !== null);
  const people = await loadPersonNameMap(
    valid.filter((player) => !hockeyPlayerName(player)).map((player) => player.personId),
  );
  const byPlayerId = new Map<string, string>();
  for (const player of valid) {
    byPlayerId.set(player.id, hockeyPlayerName(player) || people.get(player.personId) || player.id.slice(0, 8));
  }
  const byTeamPlayerId = new Map<string, string>();
  for (const team of teams) {
    for (const row of team.roster) {
      byTeamPlayerId.set(row.id, byPlayerId.get(row.playerId) ?? row.playerId.slice(0, 8));
    }
  }
  return { byPlayerId, byTeamPlayerId };
}

export function hockeyStatusTranslationKey(status: string): string {
  if (!status) {
    return 'hockey.matches.status.scheduled';
  }
  const camel = `${status.charAt(0).toLowerCase()}${status.slice(1)}`;
  return `hockey.matches.status.${camel}`;
}

export function formatHockeyClock(totalSeconds: number): string {
  const safe = Math.max(0, totalSeconds);
  const minutes = Math.floor(safe / 60);
  const seconds = safe % 60;
  return `${minutes}:${seconds.toString().padStart(2, '0')}`;
}

export function resolveHockeyCareerPlayerId(
  match: HockeyMatchDto,
  teams: HockeyTeamDto[],
  matchActivePlayerId: string | null | undefined,
): string | undefined {
  if (!matchActivePlayerId) {
    return undefined;
  }

  for (const side of match.matchTeams) {
    const active = side.activePlayers.find((row) => row.id === matchActivePlayerId);
    if (!active) {
      continue;
    }

    const career = teams.find((team) => team.id === side.teamId);
    return career?.roster.find((row) => row.id === active.teamPlayerId)?.playerId;
  }

  return undefined;
}

/** "#7 Name", or just the name for a player dressed without a jersey number. */
export function formatJerseyName(jerseyNumber: number | null | undefined, name: string): string {
  if (jerseyNumber == null) {
    return name;
  }
  return name ? `#${jerseyNumber} ${name}` : `#${jerseyNumber}`;
}

export function hockeyActivePlayerLabel(
  match: HockeyMatchDto,
  matchActivePlayerId: string | null | undefined,
  playerNames: Map<string, string>,
): string {
  if (!matchActivePlayerId) {
    return '';
  }

  for (const side of match.matchTeams) {
    const player = side.activePlayers.find((row) => row.id === matchActivePlayerId);
    if (!player) {
      continue;
    }
    const name = playerNames.get(player.teamPlayerId) ?? '';
    return formatJerseyName(player.jerseyNumber, name);
  }

  return '';
}

export function hockeyEventPlayerLabel(
  match: HockeyMatchDto,
  event: HockeyMatchEventDto,
  playerNames: Map<string, string>
): string {
  return hockeyActivePlayerLabel(match, event.matchActivePlayerId, playerNames)
    || event.description?.trim()
    || '';
}

export function buildHockeyJerseyByCareerPlayerId(
  match: HockeyMatchDto,
  teams: HockeyTeamDto[],
): Map<string, number> {
  const jerseys = new Map<string, number>();
  for (const side of match.matchTeams) {
    const career = teams.find((team) => team.id === side.teamId);
    for (const active of side.activePlayers) {
      const playerId = career?.roster.find((row) => row.id === active.teamPlayerId)?.playerId;
      if (playerId && active.jerseyNumber != null) {
        jerseys.set(playerId, active.jerseyNumber);
      }
    }
  }
  return jerseys;
}

export function toDateTimeLocalValue(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return '';
  }
  const pad = (value: number): string => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

export function splitHockeyDateTime(iso: string): { date: string; hours: string; minutes: string } {
  const local = toDateTimeLocalValue(iso);
  const [date, time] = local.split('T');
  const [hours, minutes] = (time ?? '00:00').split(':');
  return { date: date ?? '', hours: hours ?? '', minutes: minutes ?? '' };
}

export function joinHockeyDateTime(date: string, hours: string, minutes: string): string {
  const paddedHours = hours.padStart(2, '0');
  const paddedMinutes = minutes.padStart(2, '0');
  return new Date(`${date}T${paddedHours}:${paddedMinutes}`).toISOString();
}

function isHockeyFaceoffEvent(eventType: string): boolean {
  return eventType.toLowerCase().includes('faceoff');
}

export interface HockeyFaceoffTally {
  wins: number;
  attempts: number;
}

export function formatHockeyFaceoffPercentage(wins: number, attempts: number): string {
  if (attempts <= 0) {
    return '—';
  }
  return `${((wins / attempts) * 100).toFixed(1)}%`;
}

function emptyFaceoffTally(): HockeyFaceoffTally {
  return { wins: 0, attempts: 0 };
}

function addFaceoffTally(map: Map<string, HockeyFaceoffTally>, key: string, won: boolean): void {
  const current = map.get(key) ?? emptyFaceoffTally();
  map.set(key, {
    wins: current.wins + (won ? 1 : 0),
    attempts: current.attempts + 1,
  });
}

export function countHockeyFaceoffsForActivePlayers(
  match: HockeyMatchDto,
  activePlayerIds: Set<string>,
): HockeyFaceoffTally {
  const tally = emptyFaceoffTally();
  for (const event of match.events) {
    if (!isHockeyFaceoffEvent(event.eventType)) {
      continue;
    }
    const won = Boolean(event.matchActivePlayerId && activePlayerIds.has(event.matchActivePlayerId));
    const lost = Boolean(event.losingActivePlayerId && activePlayerIds.has(event.losingActivePlayerId));
    if (!won && !lost) {
      continue;
    }
    tally.attempts += 1;
    if (won) {
      tally.wins += 1;
    }
  }
  return tally;
}

export function mergeHockeyFaceoffTally(
  recorded: HockeyFaceoffTally,
  fromEvents: HockeyFaceoffTally,
): HockeyFaceoffTally {
  const wins = Math.max(recorded.wins, fromEvents.wins);
  return {
    wins,
    attempts: Math.max(recorded.attempts, fromEvents.attempts, wins),
  };
}

export function mergeHockeyPlayerFaceoffWins(
  players: HockeyPlayerCompetitionStatisticsDto[],
  matches: HockeyMatchDto[],
): HockeyPlayerCompetitionStatisticsDto[] {
  const tallyByTeamPlayer = new Map<string, HockeyFaceoffTally>();
  for (const match of matches) {
    const teamPlayerByActive = new Map<string, string>();
    for (const side of match.matchTeams) {
      for (const entry of side.activePlayers) {
        teamPlayerByActive.set(entry.id, entry.teamPlayerId);
      }
    }
    for (const event of match.events) {
      if (!isHockeyFaceoffEvent(event.eventType)) {
        continue;
      }
      const winnerTeamPlayerId = event.matchActivePlayerId
        ? teamPlayerByActive.get(event.matchActivePlayerId)
        : undefined;
      const loserTeamPlayerId = event.losingActivePlayerId
        ? teamPlayerByActive.get(event.losingActivePlayerId)
        : undefined;
      if (winnerTeamPlayerId) {
        addFaceoffTally(tallyByTeamPlayer, winnerTeamPlayerId, true);
      }
      if (loserTeamPlayerId && loserTeamPlayerId !== winnerTeamPlayerId) {
        addFaceoffTally(tallyByTeamPlayer, loserTeamPlayerId, false);
      }
    }
  }

  return players.map((row) => {
    const fromEvents = tallyByTeamPlayer.get(row.teamPlayerId) ?? emptyFaceoffTally();
    const merged = mergeHockeyFaceoffTally(
      { wins: row.faceoffWins ?? 0, attempts: row.faceoffAttempts ?? 0 },
      fromEvents,
    );
    if (merged.wins === (row.faceoffWins ?? 0) && merged.attempts === (row.faceoffAttempts ?? 0)) {
      return row;
    }
    return {
      ...row,
      faceoffWins: merged.wins,
      faceoffAttempts: merged.attempts,
    };
  });
}

export function mergeHockeyMatchFaceoffWins(
  stats: HockeyMatchStatisticsDto,
  match: HockeyMatchDto,
): HockeyMatchStatisticsDto {
  const tallyByActive = new Map<string, HockeyFaceoffTally>();
  const winsByMatchTeam = new Map<string, number>();
  for (const event of match.events) {
    if (!isHockeyFaceoffEvent(event.eventType)) {
      continue;
    }
    if (event.matchActivePlayerId) {
      addFaceoffTally(tallyByActive, event.matchActivePlayerId, true);
    }
    if (event.losingActivePlayerId && event.losingActivePlayerId !== event.matchActivePlayerId) {
      addFaceoffTally(tallyByActive, event.losingActivePlayerId, false);
    }
    if (event.matchTeamId) {
      winsByMatchTeam.set(event.matchTeamId, (winsByMatchTeam.get(event.matchTeamId) ?? 0) + 1);
    }
  }

  return {
    ...stats,
    teams: stats.teams.map((row) => ({
      ...row,
      faceoffWins: Math.max(row.faceoffWins ?? 0, winsByMatchTeam.get(row.matchTeamId) ?? 0),
    })),
    players: stats.players.map((row) => {
      const fromEvents = row.matchActivePlayerId
        ? (tallyByActive.get(row.matchActivePlayerId) ?? emptyFaceoffTally())
        : emptyFaceoffTally();
      const merged = mergeHockeyFaceoffTally(
        { wins: row.faceoffWins ?? 0, attempts: row.faceoffAttempts ?? 0 },
        fromEvents,
      );
      return {
        ...row,
        faceoffWins: merged.wins,
        faceoffAttempts: merged.attempts,
      };
    }),
  };
}
