using Application.Features.Football.Matches.Queries;
using FluentValidation;

namespace Application.Features.Football.Matches.Validators;

public class GetPreviousFootballLineupQueryValidator : AbstractValidator<GetPreviousFootballLineupQuery>
{
    public GetPreviousFootballLineupQueryValidator()
    {
        RuleFor(query => query.MatchId).NotEmpty();
        RuleFor(query => query.TeamId).NotEmpty();
    }
}
