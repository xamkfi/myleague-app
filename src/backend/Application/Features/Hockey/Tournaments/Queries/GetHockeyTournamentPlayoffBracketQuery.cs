using Application.Common;
using Application.Features.Hockey.Tournaments.DTOs;
using MediatR;

namespace Application.Features.Hockey.Tournaments.Queries;

/// <summary>
/// Gets the knockout bracket and placement games of a hockey tournament. Best-of series are not
/// part of it.
/// </summary>
/// <param name="TournamentId">Tournament id.</param>
public record GetHockeyTournamentPlayoffBracketQuery(Guid TournamentId) : IRequest<Result<HockeyPlayoffBracketDto>>;
