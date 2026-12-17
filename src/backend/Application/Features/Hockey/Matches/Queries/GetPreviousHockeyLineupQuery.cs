using Application.Common;
using Application.Features.Common.Shared.DTOs;
using MediatR;

namespace Application.Features.Hockey.Matches.Queries;

/// <summary>
/// Gets the lineup the team used in its latest match before <paramref name="MatchId"/>.
/// </summary>
public record GetPreviousHockeyLineupQuery(Guid MatchId, Guid TeamId) : IRequest<Result<PreviousLineupDto>>;
