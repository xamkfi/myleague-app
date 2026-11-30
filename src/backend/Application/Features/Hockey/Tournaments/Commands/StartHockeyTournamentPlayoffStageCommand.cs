using Application.Common;
using Application.Features.Hockey.Tournaments.DTOs;
using MediatR;

namespace Application.Features.Hockey.Tournaments.Commands;

/// <summary>
/// Starts the tournament playoff stage and, unless <paramref name="GenerateBracket"/> is false,
/// generates the knockout bracket from the group standings.
/// </summary>
/// <param name="TournamentId">Tournament id.</param>
/// <param name="GenerateBracket">When false, only the stage changes and the admin adds the playoff matches by hand.</param>
public record StartHockeyTournamentPlayoffStageCommand(
    Guid TournamentId,
    bool GenerateBracket = true) : IRequest<Result<HockeyTournamentDto>>;
