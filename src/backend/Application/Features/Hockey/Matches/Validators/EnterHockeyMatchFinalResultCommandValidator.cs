using Application.Features.Hockey.Matches.Commands;
using FluentValidation;

namespace Application.Features.Hockey.Matches.Validators;

/// <summary>
/// Validator for <see cref="EnterHockeyMatchFinalResultCommand"/>.
/// </summary>
public class EnterHockeyMatchFinalResultCommandValidator : AbstractValidator<EnterHockeyMatchFinalResultCommand>
{
    public EnterHockeyMatchFinalResultCommandValidator()
    {
        RuleFor(x => x.MatchId).NotEmpty().WithMessage("Match ID is required");
        RuleFor(x => x.HomeGoals).InclusiveBetween(0, 99).WithMessage("Home goals must be between 0 and 99");
        RuleFor(x => x.AwayGoals).InclusiveBetween(0, 99).WithMessage("Away goals must be between 0 and 99");
        RuleFor(x => x.Decision).IsInEnum().WithMessage("Unknown match decision");
    }
}
