using Application.Features.Football.Matches.Commands;
using FluentValidation;

namespace Application.Features.Football.Matches.Validators;

/// <summary>
/// Validator for <see cref="EnterFootballMatchFinalResultCommand"/>.
/// </summary>
public class EnterFootballMatchFinalResultCommandValidator : AbstractValidator<EnterFootballMatchFinalResultCommand>
{
    public EnterFootballMatchFinalResultCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Match ID is required");
        RuleFor(x => x.HomeGoals).InclusiveBetween(0, 99).WithMessage("Home goals must be between 0 and 99");
        RuleFor(x => x.AwayGoals).InclusiveBetween(0, 99).WithMessage("Away goals must be between 0 and 99");
        RuleFor(x => x.Decision).IsInEnum().WithMessage("Unknown match decision");
    }
}
