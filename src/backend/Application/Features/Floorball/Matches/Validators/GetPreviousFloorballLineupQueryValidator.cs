using Application.Features.Floorball.Matches.Queries;
using FluentValidation;

namespace Application.Features.Floorball.Matches.Validators;

public class GetPreviousFloorballLineupQueryValidator : AbstractValidator<GetPreviousFloorballLineupQuery>
{
    public GetPreviousFloorballLineupQueryValidator()
    {
        RuleFor(query => query.MatchId).NotEmpty();
        RuleFor(query => query.TeamId).NotEmpty();
    }
}
