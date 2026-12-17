# MyLeague domain glossary

This glossary defines the key terms in the MyLeague domain model for floorball, football, and ice hockey. These terms form the ubiquitous language shared by developers and domain experts.

## Core Entities

### Person
A physical person in the system. A Person can have multiple roles (Player, Referee, Coach, etc.). Person stores basic identity information and contact details. Data-subject flags record a processing restriction, an objection to legitimate interest, and the UTC time identity data was anonymized.

### Club
An organization that manages and sponsors floorball teams. A Club typically has multiple teams, possibly in different divisions.

### FooterContact
An entry in the public site footer. `Section` is Contact, SeasonalSports, or OtherActivities. Contact rows may include details, email, and phone; the other sections are a title plus an optional link.

### Advertisement
An image ad on the public home page, optionally linked to an http(s) address. `Slot` (`AdSlot`) is LeftTop, LeftBottom, RightTop, RightBottom, or BottomCenter. An ad is shown only while `IsActive` is true and the current time is inside its optional `StartsAt`–`EndsAt` window (start inclusive, end exclusive). Several ads in one slot rotate in `SortOrder`.

### SiteSettings
A singleton row of site-owned configuration. Authentication timings: access-token minutes, refresh-token days, login-code minutes and max attempts, and how many minutes before access-token expiry the session reminder appears. Also stores the yearly player-licence cutoff (month and day, default 1 May) and the last calendar year that cutoff was applied. Secrets stay in application configuration.

### Player licence
A sport-specific team roster membership that is treated as paid while it is active. The fee is per team and season (`FloorballTeamPlayer` / `FootballTeamPlayer` `IsActive`, or hockey `RosterStatus`), not a person-level flag. On the configured cutoff each year, open (non-completed competition and base-roster) memberships become inactive until an admin marks them paid again.

### FloorballTeam
A floorball team belonging to a Club, competing in a specific Division. The team is long-lived; roster membership is scoped by competition (`CompetitionId` null = base roster, otherwise a season or tournament).

### FloorballSeason
A specific season of floorball competition, defined by start and end dates. Contains multiple matches.

### Season content block
An ordered intro card on a season's public pages. Each block has a title and HTML body (`ContentHtml`). Admins can add, reorder, and delete any number of blocks per season. The same shape exists for floorball, football, and hockey seasons.

### FloorballMatch
A single floorball game between two teams (home and away). Tracks scores, events, periods, status, referees, etc.

### FloorballPlayer
A Person with a player role in floorball. Tracks player-specific attributes like position preferences and career statistics. `IsLoanGoalkeeper` marks the one reusable loan-goalkeeper placeholder on a team. `IsLoanPlayer` and `LoanPlayerNumber` mark reusable loan-player placeholders (Lainapelaaja #1, #2, …). Football and hockey players use the same flags.

### Loan goalkeeper
A placeholder player named Lainavahti that a team can select as the match goalkeeper when it has no named goalkeeper. Each team has at most one. The same player is added to a competition roster the first time that competition needs them. Jersey number is left empty.

### Loan player
A placeholder field player named Lainapelaaja #N that a team can add to a match lineup when it is short of players. A team can have several. The next request reuses the lowest-numbered existing loan players and creates only the missing ones. Each gets the lowest jersey number from 1 to 99 that no other player on the team is using. The same player is added to a competition roster the first time that competition needs them. Floorball defaults the roster position to forward, hockey to center, and football to midfielder.

### FloorballReferee 
A Person with a referee role in floorball. Tracks referee-specific attributes like license status and match count.

### FloorballTeamManager
A Person with a team management role. Handles administrative responsibilities for a floorball team.

### User role
A `User` has one `UserRole`. `SystemAdmin` has full access. `ClubAdmin` manages the clubs it is linked to through `ClubManager`, their teams, and match-day rosters. `MatchOfficial` (toimitsija) runs any match live in every sport: events, timer, periods, match rosters, and start, finish or reopen. It has no other admin access. A match official user is not the same as a referee or `HockeyOfficial` profile, or a match scorekeeper; those are `Person` assignments on a match and grant no access.

## Value Objects

### Address
Represents a physical address with street, city, postal code, and country.

### ContactInfo
Represents contact details with email and phone numbers.

### Position
Represents a player's position preferences in floorball. Contains primary and secondary positions.

### Score
Represents the score of a floorball match with home and away scores.

### FloorballTeamPlayer
Represents a player's assignment to a specific team in one roster scope (`CompetitionId`), including jersey number and team-specific statistics.

## Enums

### FloorballPosition
The playing positions in floorball: Forward, Center, Defender, Goalkeeper.

### FloorballDivision
The competition divisions/levels in floorball.

### FloorballMatchStatus
The status of a match: Scheduled, In Progress, Completed, Postponed, Cancelled.

A match started by mistake can go back to Scheduled with `RevertToScheduled` while it is live, the score is 0-0 and nothing has been recorded (in hockey, period start/end markers do not count). Its period state and timer are cleared, so the next start begins from 00:00. Football and hockey matches follow the same rule.

### FloorballEventType
Types of events that can occur during a match: Goal, Penalty, etc.

### FloorballPenaltyType
Types of penalties that can be assigned during a floorball match. The penalty length is stored in minutes: a double minor (2+2) is one four-minute penalty. Older matches also contain five-minute penalties.

### MatchDecision
The phase of play that decided a match: `Regulation`, `Overtime` or `Shootout`. Floorball and football set it with `SetDecidedIn`, which only works on a match in progress. The call sets the overtime and shootout flags and moves the deciding goal to the matching period, so the match must be level without its last goal. A match with events in overtime periods cannot go back to `Regulation`. Hockey stores the same fact as `ResultType`.

### Result-only match
A match whose final score was entered without events (`IsResultOnly`), through `EnterFinalResult` on `FloorballMatch`, `FootballMatch` and `HockeyMatch`. The match does not need to be started, and no players, goalies or officials are needed. It is finished at once. The regular periods stay 0–0; an overtime or shootout decision adds that period with the deciding goal. A match with goal events cannot get a result this way, and goals cannot be recorded on a result-only match. Reopening it resets the score to 0–0.

### Match start requirements
What a tournament match needs before it can start: `RequireOfficialsToStart` and `RequireLineupToStart` on each sport's tournament (goalies in floorball and hockey, the lineup in football). Both default to true and can change while the tournament runs (`SetMatchStartRequirements`). The match reads them through `RequiresOfficialsToStart` / `RequiresLineupToStart`; season matches always require both. Hockey has no backend start checks, so there the flags only steer the admin UI.

### Playoff bracket, bye and placement game
Floorball, football and hockey tournaments generate a single-elimination bracket for 2–8 qualifiers from any number of groups. Qualifiers are seeded across groups (A1, B1, A2, B2, …) and placed 1v8, 4v5, 2v7, 3v6. When there are fewer teams than bracket places, the top seeds get a bye straight into the next round, so a round can have gaps in its match order. A third-place (bronze) match is added only when both semifinals are played. A placement game (`PlayoffRound = PlacementGame`, with `PlacementPosition` and an optional `PlayoffLabel`) decides a placing outside the championship bracket; admins add it, and any other playoff match, by hand. `IsChampionshipBracketMatch` is true for bracket rounds and false for placement games, which can be reopened and deleted like group matches. Playoff matches never count towards the group or season standings.

### Converting a group match into a playoff match
`ConvertToPlayoffMatch` on `FloorballMatch`, `FootballMatch` and `HockeyMatch` turns a tournament group match into a playoff or placement match, for example a placement game that was entered as a group match. The match leaves its group (`TournamentGroupId` becomes null; hockey also sets `MatchType = TournamentPlayoff` and `CountsTowardStandings = false`), so it drops out of the group and tournament standings. A played match keeps its result and player statistics, so it must not be a draw. Cancelled matches cannot be converted.

### Tournament rule changes
Matches copy their rules when they are created. Saving unchanged tournament rules is always allowed. The group-stage rules (floorball and football `GroupStageMatchRules`; hockey format, group stage, standing rules and match rules) are locked once a group match exists. The playoff settings (playoff stage on or off, teams advancing per group, third-place or bronze game, placement games, playoff match rules) stay editable until the first playoff match exists, so playoffs can still be turned on during the group stage.

### Missed penalty
A penalty shot or penalty kick that did not go in: `FloorballMissedPenalty`, `FootballMissedPenalty` and `HockeyMissedPenaltyShot`. It records the shooter, the period and the time. It does not change the score, the shots or the saves.

### Delayed penalty goal
A goal scored while a penalty against the other team was waiting to be called (`WasDelayedPenalty` on `FloorballGoal` and `HockeyGoal`). It can be combined with power play, short-handed and empty-net marks.

### Goalie statistics
`FloorballGoal.GoalieId` is the goalie who conceded the goal. Own goals, empty-net goals and shootout goals have none. Goals against average is goals against divided by games played, in floorball and hockey. A match counts as played for every goalie who was in goal. Floorball shots are counted from the goals and saves of the match, not stored as running totals. `MoveGoalieEvents` moves saves and conceded goals from one goalie to another when the wrong goalie was marked.

## Domain Events

### FloorballMatchCreatedEvent
Raised when a new floorball match is created.

### FloorballMatchRescheduledEvent
Raised when a match's schedule is changed.

### FloorballMatchStatusChangedEvent
Raised when a match's status changes (e.g., from Scheduled to In Progress).

### FloorballGoalScoredEvent
Raised when a goal is scored during a match.

### FloorballPenaltyAssignedEvent
Raised when a penalty is assigned during a match.

### FloorballOfficialAssignedEvent
Raised when a referee is assigned to a match.

## News Article
A published piece of content containing information relevant to the league, including match reports, announcements, player updates, and general league news. Each article has a unique identifier, title, HTML content, and optional metadata such as author, category, and tags.
## News Category
A high-level classification system for organizing news content into logical groups such as Match Reports, League News, Player Updates, Team News, Announcements, Events, Transfers, Injuries, and Awards.
## News Tags
Flexible labels applied to news articles for enhanced organization and searchability. Tags allow for cross-cutting categorization beyond the primary category system.
## Content HTML
Rich formatted content of a news article stored as HTML markup, allowing for proper formatting, links, and embedded media within the article body.
## News Summary
An optional brief description or excerpt of a news article used for preview purposes in lists, feeds, or search results.

## Previous lineup
The lineup of a team's latest earlier match, not cancelled, that has one. All three sports can copy it into another match, for example the second match of the same evening. It only fills the selection; saving goes through the normal lineup rules, and players are matched by player id so it works across competitions.

## Hockey

### HockeyCompetition
Abstract TPH root for hockey seasons and tournaments. Owns registered teams, matches, divisions and playoffs. `TeamCategory` (Adult, Youth, Women) is the audience filter used by public lists, same as floorball and football competitions. In all three sports it can be changed in any status, including completed, because it only decides where a competition is shown. Admins move a season with `PUT /api/{Sport}Season/{id}/team-category`. `CompetitionType` is stored as the string discriminator `Season` or `Tournament`.

### HockeyMatch
A hockey game between two sides (`HockeyMatchTeam` home/away). A dressed player (`HockeyMatchActivePlayer`) may have no jersey number, and any dressed player can keep goal: the goalkeeper chosen for the match is marked `IsGoalie` for that match only, whatever their registered position. Playoff bracket progress is stored on the match (`PlayoffRound`, `PlayoffMatchOrder`, `NextMatchId`, `NextMatchSlot`), matching floorball. Series wins are derived from finished match scores, not a stored win counter.

Each `HockeyPeriodScore` row holds that period's goals, recounted from the `HockeyGoal` events whenever a goal is added, edited, or removed.

The lineup is a `HockeyMatchPlayerSelection` of `HockeyMatchActivePlayer` rows. Events point at these rows, so `SyncPlayerSelection` edits the lineup in place: removed players are deactivated, returning players are reactivated, and a player who has events in the match cannot be removed. An admin can correct the lineup in any match status, and a correction on a finished match recalculates its statistics. Events of a finished match are locked, so removing a player who has events means reopening the match, fixing the events, and finishing it again. Floorball and football lineups can be edited before and during the match, and the same rule applies: a player who is referenced by a goal, assist, penalty, missed penalty, card or substitution cannot be removed. They lock once the match is completed, because games played are counted from the lineup at completion; reopening the match unlocks them.

### HockeyPenaltyOffence
The offence on a hockey penalty, stored as its name. `IllegalCheck` covers an illegal hit that no more specific offence describes, and `Other` covers anything not listed. The match desk offers a shorter list of offences; the rest are kept for matches that already use them.

### HockeyPlayoffSeries
Best-of series within a hockey competition. Completing enough finished match wins marks the series winner via `HockeyCompetition.CompletePlayoffSeries`.

### HockeyStatisticsCache
JSON read-model cache for hockey statistics keyed by competition/scope. Invalidated when competition statistics are reset. Not the source of truth.

### HockeyOfficial
Official profile linked to a `Person`. Assigned to matches as `HockeyMatchOfficial`.

## Football

### FootballMatch
A hobby football game between two teams. Tracks scores, halves, cards, substitutions, extra time and penalty shootouts. Match rules (half length, goalkeeper requirement, extra time) are snapshotted from the competition. A lineup lists the players who take part; its size is not limited and it is not split into starters and substitutes. A match can start when both lineups have a player and, if the rules require it, a goalkeeper. A goalkeeper has a clean sheet in a completed match where the opponent scored no goals outside the penalty shootout.

### FootballMatchRules
Configurable match timing and roster rules: number of halves, half duration, players on field (5–11, informative only), unlimited or limited substitutions, extra time and penalty shootout flags.

### FootballStandingRules
Point allocation for league tables. Default is 3 points for a regulation win, 1 for a draw, and 0 for a regulation loss. Extra time and penalty shootouts default to the same 3 and 0, and a season can set different overtime win and loss points.

### FloorballStandingRules
Point allocation for a floorball season table. Default is 3 for a regulation win, 1 for a draw, 2 for a win in overtime or a shootout, and 1 for a loss in overtime or a shootout. A regulation loss is 0. Tournaments keep the older shootout-only split.

### All-time player statistics
A public ranking that sums a player's competition statistics across seasons, and optionally tournaments, inside one team category. Loan placeholders are left out. The team shown is the team from the latest competition. The totals are calculated when the list is requested. They are not the player's `CareerGoals` or `CareerAssists` fields.

## Historical names

Floorball and football keep `Referee`, `TeamManager`, and `*SeasonStatistics` as class names, HTTP routes, and table names. Hockey uses `Official`, `TeamStaff`, and `*CompetitionStatistics` for the same ideas. New code uses the name already established for that sport. Do not introduce a fourth word, and do not rename the persisted floorball or football names without a dedicated migration.

The EF history folder `Migrations/FloorBallDb` stays. Public floorball URLs stay `/league`, `/match`, `/team`, and `/tournaments`.

## Aggregate Roots

1. **Club** — membership and teams
2. **Person** — identity and contacts
3. **User** — login account linked to a person
4. **Division** — shared age or skill band referenced by competitions
5. **FloorballSeason** / **FloorballTournament** — schedule and participating teams. Football and hockey have the same pair on `FootballCompetition` and `HockeyCompetition`
6. **FloorballMatch**, **FootballMatch**, **HockeyMatch** — one game and its events
7. **FloorballTeam**, **FootballTeam**, **HockeyTeam** — roster and team details
8. **FloorballPlayer**, **FootballPlayer**, **HockeyPlayer** — sport-specific player profile
9. **FloorballTeamManager** / **FootballTeamManager** / **HockeyTeamStaff** — team administration
10. **FloorballReferee** / **FootballReferee** / **HockeyOfficial** — match official profile
