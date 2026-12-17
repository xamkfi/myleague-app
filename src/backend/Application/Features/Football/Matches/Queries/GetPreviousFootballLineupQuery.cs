using Application.Common;
using Application.Features.Common.Shared.DTOs;
using MediatR;

namespace Application.Features.Football.Matches.Queries;

/// <summary>
/// Gets the lineup the team used in its latest match before <paramref name="MatchId"/>.
/// </summary>
public record GetPreviousFootballLineupQuery(Guid MatchId, Guid TeamId) : IRequest<Result<PreviousLineupDto>>;
