using Application.Common;
using Application.Features.Football.Tournaments.Commands;
using Application.Features.Football.Tournaments.DTOs;
using Application.Features.Football.Tournaments.Mappings;
using Domain.Entities.Football.Competitions;
using Domain.Repositories.Football;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Football.Tournaments.Handlers;

/// <summary>
/// Handler for <see cref="SetFootballTournamentStartRequirementsCommand"/>.
/// </summary>
public class SetTournamentStartRequirementsHandler : IRequestHandler<SetFootballTournamentStartRequirementsCommand, Result<FootballTournamentDto>>
{
    private readonly IFootballTournamentRepository _tournamentRepository;
    private readonly IFootballUnitOfWork _unitOfWork;
    private readonly ILogger<SetTournamentStartRequirementsHandler> _logger;

    public SetTournamentStartRequirementsHandler(
        IFootballTournamentRepository tournamentRepository,
        IFootballUnitOfWork unitOfWork,
        ILogger<SetTournamentStartRequirementsHandler> logger)
    {
        _tournamentRepository = tournamentRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<FootballTournamentDto>> Handle(SetFootballTournamentStartRequirementsCommand request, CancellationToken cancellationToken)
    {
        FootballTournament? tournament = await _tournamentRepository.GetByIdWithGroupsAsync(request.CompetitionId, cancellationToken);
        if (tournament == null)
        {
            return Result<FootballTournamentDto>.NotFound("FootballTournament", request.CompetitionId);
        }

        try
        {
            tournament.SetMatchStartRequirements(request.RequireOfficials, request.RequireLineup);
        }
        catch (InvalidOperationException ex)
        {
            return Result<FootballTournamentDto>.Failure(ex.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Set match start requirements for tournament {TournamentId}: officials={RequireOfficials}, lineup={RequireLineup}",
            tournament.Id, request.RequireOfficials, request.RequireLineup);

        return Result<FootballTournamentDto>.Success(FootballTournamentMapper.ToDto(tournament));
    }
}
