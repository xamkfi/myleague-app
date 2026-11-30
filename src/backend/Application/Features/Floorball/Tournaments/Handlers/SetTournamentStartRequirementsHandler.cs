using Application.Common;
using Application.Features.Floorball.Tournaments.Commands;
using Application.Features.Floorball.Tournaments.DTOs;
using Application.Features.Floorball.Tournaments.Mappings;
using Domain.Entities.Floorball.Competitions;
using Domain.Repositories.Floorball;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Floorball.Tournaments.Handlers;

/// <summary>
/// Handler for <see cref="SetFloorballTournamentStartRequirementsCommand"/>.
/// </summary>
public class SetTournamentStartRequirementsHandler : IRequestHandler<SetFloorballTournamentStartRequirementsCommand, Result<FloorballTournamentDto>>
{
    private readonly IFloorballTournamentRepository _tournamentRepository;
    private readonly IFloorballUnitOfWork _unitOfWork;
    private readonly ILogger<SetTournamentStartRequirementsHandler> _logger;

    public SetTournamentStartRequirementsHandler(
        IFloorballTournamentRepository tournamentRepository,
        IFloorballUnitOfWork unitOfWork,
        ILogger<SetTournamentStartRequirementsHandler> logger)
    {
        _tournamentRepository = tournamentRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<FloorballTournamentDto>> Handle(SetFloorballTournamentStartRequirementsCommand request, CancellationToken cancellationToken)
    {
        FloorballTournament? tournament = await _tournamentRepository.GetByIdWithGroupsAsync(request.CompetitionId, cancellationToken);
        if (tournament == null)
        {
            return Result<FloorballTournamentDto>.NotFound("FloorballTournament", request.CompetitionId);
        }

        try
        {
            tournament.SetMatchStartRequirements(request.RequireOfficials, request.RequireLineup);
        }
        catch (InvalidOperationException ex)
        {
            return Result<FloorballTournamentDto>.Failure(ex.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Set match start requirements for tournament {TournamentId}: officials={RequireOfficials}, lineup={RequireLineup}",
            tournament.Id, request.RequireOfficials, request.RequireLineup);

        return Result<FloorballTournamentDto>.Success(FloorballTournamentMapper.ToDto(tournament));
    }
}
