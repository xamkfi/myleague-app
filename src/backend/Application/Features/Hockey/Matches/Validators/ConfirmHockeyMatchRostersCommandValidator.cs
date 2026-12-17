using Application.Features.Hockey.Matches.Commands;
using FluentValidation;

namespace Application.Features.Hockey.Matches.Validators;

public class ConfirmHockeyMatchRostersCommandValidator : AbstractValidator<ConfirmHockeyMatchRostersCommand>
{
    public ConfirmHockeyMatchRostersCommandValidator()
    {
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.Source).IsInEnum();
        RuleFor(x => x.Sides).NotEmpty();
        RuleFor(x => x.Sides)
            .Must(sides => sides.Select(side => side.MatchTeamId).Distinct().Count() == sides.Count)
            .WithMessage("Each match side can be given only once.");
        RuleForEach(x => x.Sides).ChildRules(side =>
        {
            side.RuleFor(s => s.MatchTeamId).NotEmpty();
            side.RuleFor(s => s.TeamPlayerIds).NotEmpty().WithMessage("At least one team player is required.");
        });
    }
}
