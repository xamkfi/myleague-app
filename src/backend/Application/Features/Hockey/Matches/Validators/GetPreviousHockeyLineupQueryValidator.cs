using Application.Features.Hockey.Matches.Queries;
using FluentValidation;

namespace Application.Features.Hockey.Matches.Validators;

public class GetPreviousHockeyLineupQueryValidator : AbstractValidator<GetPreviousHockeyLineupQuery>
{
    public GetPreviousHockeyLineupQueryValidator()
    {
        RuleFor(query => query.MatchId).NotEmpty();
        RuleFor(query => query.TeamId).NotEmpty();
    }
}
