using Application.Features.Floorball.Tournaments.Commands;
using FluentValidation;

namespace Application.Features.Floorball.Tournaments.Validators;

/// <summary>
/// Validator for <see cref="SetFloorballTournamentStartRequirementsCommand"/>.
/// </summary>
public class SetFloorballTournamentStartRequirementsCommandValidator : AbstractValidator<SetFloorballTournamentStartRequirementsCommand>
{
    public SetFloorballTournamentStartRequirementsCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty().WithMessage("Tournament ID is required");
    }
}
