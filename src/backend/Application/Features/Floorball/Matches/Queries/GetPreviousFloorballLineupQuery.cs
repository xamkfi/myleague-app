using Application.Common;
using Application.Features.Common.Shared.DTOs;
using MediatR;

namespace Application.Features.Floorball.Matches.Queries;

/// <summary>
/// Gets the lineup the team used in its latest match before <paramref name="MatchId"/>.
/// </summary>
public record GetPreviousFloorballLineupQuery(Guid MatchId, Guid TeamId) : IRequest<Result<PreviousLineupDto>>;
