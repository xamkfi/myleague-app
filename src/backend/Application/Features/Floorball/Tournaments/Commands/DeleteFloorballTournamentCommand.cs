using Application.Common;
using MediatR;

namespace Application.Features.Floorball.Tournaments.Commands;

/// <summary>
/// Command for deleting a floorball tournament. <c>Force</c> also deletes its matches, including played ones.
/// </summary>
public record DeleteFloorballTournamentCommand(
    Guid CompetitionId,
    bool Force = false) : IRequest<Result>;
