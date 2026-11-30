using Application.Features.Floorball.Matches.Commands;
using FluentValidation;

namespace Application.Features.Floorball.Matches.Validators;

/// <summary>
/// Validator for <see cref="EnterFloorballMatchFinalResultCommand"/>.
/// </summary>
public class EnterFloorballMatchFinalResultCommandValidator : AbstractValidator<EnterFloorballMatchFinalResultCommand>
{
    public EnterFloorballMatchFinalResultCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Match ID is required");
        RuleFor(x => x.HomeGoals).InclusiveBetween(0, 99).WithMessage("Home goals must be between 0 and 99");
        RuleFor(x => x.AwayGoals).InclusiveBetween(0, 99).WithMessage("Away goals must be between 0 and 99");
        RuleFor(x => x.Decision).IsInEnum().WithMessage("Unknown match decision");
    }
}
