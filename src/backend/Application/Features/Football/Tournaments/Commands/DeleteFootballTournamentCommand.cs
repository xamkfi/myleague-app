using Application.Common;
using MediatR;

namespace Application.Features.Football.Tournaments.Commands;

/// <summary>
/// Command for deleting a football tournament. <c>Force</c> also deletes its matches, including played ones.
/// </summary>
public record DeleteFootballTournamentCommand(
    Guid CompetitionId,
    bool Force = false) : IRequest<Result>;
