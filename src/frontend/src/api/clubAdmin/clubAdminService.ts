import { API_URL } from '../../constants/config';
import { authFetch } from '../utils/authFetch';
import { parseErrorResponse } from '../utils/ParseErrorResponse';
import type { ApiResponse } from '../../types/common/apiResponseType';
import type { ClubAdminClub, ClubAdminSport } from '../../types/clubAdmin/clubAdminTypes';
import type { FloorballMatchDto, FloorballPosition, FloorballTeamPlayer } from '../../types/floorball/floorballTypes';
import type { FootballMatchDto, FootballPosition, FootballTeamPlayer } from '../../types/football/footballTypes';
import type { HockeyMatchDto, HockeyTeamPlayerDto } from '../../types/hockey/hockeyTypes';

const BASE_URL = `${API_URL}/club-admin`;

async function parseResponse<T>(response: Response, defaultError: string): Promise<T> {
  const apiResponse: ApiResponse<T> = await response.json();
  if (!response.ok || !apiResponse.success) {
    const errorMessage = await parseErrorResponse(apiResponse, defaultError);
    throw new Error(errorMessage || defaultError);
  }
  return apiResponse.data;
}

function teamIdsQuery(teamIds: string[]): string {
  const params = new URLSearchParams();
  for (const teamId of teamIds) {
    params.append('teamIds', teamId);
  }
  return params.toString();
}

export const clubAdminService = {
  /** Gets all clubs (with their teams in both sports) the current user manages. */
  getMyClubs: async (): Promise<ClubAdminClub[]> => {
    const response = await authFetch(`${BASE_URL}/my-clubs`);
    return parseResponse<ClubAdminClub[]>(response, 'Failed to load your clubs');
  },

  /** Gets the upcoming (scheduled) floorball matches for several managed teams, earliest first. */
  getFloorballUpcomingMatches: async (teamIds: string[]): Promise<FloorballMatchDto[]> => {
    if (teamIds.length === 0) return [];
    const response = await authFetch(`${BASE_URL}/floorball/upcoming-matches?${teamIdsQuery(teamIds)}`);
    return parseResponse<FloorballMatchDto[]>(response, 'Failed to load upcoming matches');
  },

  /** Gets the upcoming (scheduled) football matches for several managed teams, earliest first. */
  getFootballUpcomingMatches: async (teamIds: string[]): Promise<FootballMatchDto[]> => {
    if (teamIds.length === 0) return [];
    const response = await authFetch(`${BASE_URL}/football/upcoming-matches?${teamIdsQuery(teamIds)}`);
    return parseResponse<FootballMatchDto[]>(response, 'Failed to load upcoming matches');
  },

  /** Gets the upcoming (scheduled) hockey matches for several managed teams, earliest first. */
  getHockeyUpcomingMatches: async (teamIds: string[]): Promise<HockeyMatchDto[]> => {
    if (teamIds.length === 0) return [];
    const response = await authFetch(`${BASE_URL}/hockey/upcoming-matches?${teamIdsQuery(teamIds)}`);
    return parseResponse<HockeyMatchDto[]>(response, 'Failed to load upcoming matches');
  },

  /** Updates a roster player's jersey number on a managed team. */
  updateJerseyNumber: async (
    sport: ClubAdminSport,
    teamId: string,
    playerId: string,
    jerseyNumber: number | null,
  ): Promise<FloorballTeamPlayer | FootballTeamPlayer | HockeyTeamPlayerDto> => {
    const response = await authFetch(
      `${BASE_URL}/${sport}/teams/${teamId}/players/${playerId}/jersey-number`,
      {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ jerseyNumber }),
      },
    );
    return parseResponse<FloorballTeamPlayer | FootballTeamPlayer | HockeyTeamPlayerDto>(
      response,
      'Failed to update jersey number',
    );
  },

  /** Announces the active roster for one team in an upcoming floorball match. */
  announceFloorballRoster: async (
    matchId: string,
    teamId: string,
    payload: { players: { playerId: string; position: FloorballPosition }[]; goalieId: string | null },
  ): Promise<FloorballMatchDto> => {
    const response = await authFetch(
      `${BASE_URL}/floorball/matches/${matchId}/teams/${teamId}/roster`,
      {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      },
    );
    return parseResponse<FloorballMatchDto>(response, 'Failed to announce match roster');
  },

  /** Announces the lineup for one team in an upcoming football match. */
  announceFootballLineup: async (
    matchId: string,
    teamId: string,
    players: { playerId: string; position: FootballPosition; isOnField: boolean }[],
  ): Promise<FootballMatchDto> => {
    const response = await authFetch(
      `${BASE_URL}/football/matches/${matchId}/teams/${teamId}/lineup`,
      {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ players }),
      },
    );
    return parseResponse<FootballMatchDto>(response, 'Failed to announce match lineup');
  },

  /** Announces the match-day roster for one team in an upcoming hockey match. */
  announceHockeyRoster: async (
    matchId: string,
    teamId: string,
    teamPlayerIds: string[],
    goalieTeamPlayerId?: string,
  ): Promise<HockeyMatchDto> => {
    const response = await authFetch(
      `${BASE_URL}/hockey/matches/${matchId}/teams/${teamId}/roster`,
      {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ teamPlayerIds, goalieTeamPlayerId }),
      },
    );
    return parseResponse<HockeyMatchDto>(response, 'Failed to announce match roster');
  },
};
