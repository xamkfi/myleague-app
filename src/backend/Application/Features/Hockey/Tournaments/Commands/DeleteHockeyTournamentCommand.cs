using Application.Common;
using MediatR;

namespace Application.Features.Hockey.Tournaments.Commands;

/// <summary>
/// Deletes a hockey tournament. <c>Force</c> also deletes its matches, including played ones.
/// </summary>
public record DeleteHockeyTournamentCommand(Guid Id, bool Force = false) : IRequest<Result>;
