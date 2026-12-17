using Application.Features.Hockey.Tournaments.Commands;
using FluentValidation;

namespace Application.Features.Hockey.Tournaments.Validators;

/// <summary>
/// Validator for <see cref="DeleteHockeyTournamentCommand"/>.
/// </summary>
public class DeleteHockeyTournamentCommandValidator : AbstractValidator<DeleteHockeyTournamentCommand>
{
    public DeleteHockeyTournamentCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty()
            .WithMessage("Tournament ID is required");
    }
}
