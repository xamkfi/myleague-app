using Application.Features.Football.Tournaments.Commands;
using FluentValidation;

namespace Application.Features.Football.Tournaments.Validators;

/// <summary>
/// Validator for <see cref="SetFootballTournamentStartRequirementsCommand"/>.
/// </summary>
public class SetFootballTournamentStartRequirementsCommandValidator : AbstractValidator<SetFootballTournamentStartRequirementsCommand>
{
    public SetFootballTournamentStartRequirementsCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty().WithMessage("Tournament ID is required");
    }
}
