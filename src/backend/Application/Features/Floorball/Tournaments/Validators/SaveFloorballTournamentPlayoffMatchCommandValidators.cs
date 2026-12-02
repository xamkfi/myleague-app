using Application.Features.Floorball.Tournaments.Commands;
using Domain.Enums.Floorball;
using FluentValidation;

namespace Application.Features.Floorball.Tournaments.Validators;

/// <summary>
/// Validator for <see cref="FloorballPlayoffMatchInput"/>.
/// </summary>
public class FloorballPlayoffMatchInputValidator : AbstractValidator<FloorballPlayoffMatchInput>
{
    public FloorballPlayoffMatchInputValidator()
    {
        RuleFor(x => x.Round).IsInEnum().NotEqual(FloorballPlayoffRound.None).WithMessage("Playoff round is required");
        RuleFor(x => x.Order).InclusiveBetween(0, 63).WithMessage("Order must be between 0 and 63");
        RuleFor(x => x.ScheduledDateTime).NotEmpty().WithMessage("Match time is required");
        RuleFor(x => x.Venue).MaximumLength(200);
        RuleFor(x => x.Label).MaximumLength(100);
        RuleFor(x => x)
            .Must(x => x.HomeTeamId == null || x.HomeTeamId != x.AwayTeamId)
            .WithMessage("Home team and away team cannot be the same team");
        RuleFor(x => x)
            .Must(x => x.NextMatchId.HasValue == x.NextMatchSlot.HasValue)
            .WithMessage("Next match and its slot must be given together");
        RuleFor(x => x.PlacementPosition)
            .InclusiveBetween(1, 99)
            .When(x => x.PlacementPosition.HasValue);
        RuleFor(x => x.PlacementPosition)
            .Null()
            .When(x => x.Round != FloorballPlayoffRound.PlacementGame)
            .WithMessage("Only a placement game has a placing");
    }
}

/// <summary>
/// Validator for <see cref="CreateFloorballTournamentPlayoffMatchCommand"/>.
/// </summary>
public class CreateFloorballTournamentPlayoffMatchCommandValidator : AbstractValidator<CreateFloorballTournamentPlayoffMatchCommand>
{
    public CreateFloorballTournamentPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty();
        RuleFor(x => x.Match).NotNull().SetValidator(new FloorballPlayoffMatchInputValidator());
    }
}

/// <summary>
/// Validator for <see cref="UpdateFloorballTournamentPlayoffMatchCommand"/>.
/// </summary>
public class UpdateFloorballTournamentPlayoffMatchCommandValidator : AbstractValidator<UpdateFloorballTournamentPlayoffMatchCommand>
{
    public UpdateFloorballTournamentPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty();
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.Match).NotNull().SetValidator(new FloorballPlayoffMatchInputValidator());
    }
}

/// <summary>
/// Validator for <see cref="ConvertFloorballMatchToPlayoffMatchCommand"/>.
/// </summary>
public class ConvertFloorballMatchToPlayoffMatchCommandValidator : AbstractValidator<ConvertFloorballMatchToPlayoffMatchCommand>
{
    public ConvertFloorballMatchToPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty();
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.Round).IsInEnum().NotEqual(FloorballPlayoffRound.None).WithMessage("Playoff round is required");
        RuleFor(x => x.Order).InclusiveBetween(0, 63).WithMessage("Order must be between 0 and 63");
        RuleFor(x => x.Label).MaximumLength(100);
        RuleFor(x => x.PlacementPosition)
            .InclusiveBetween(1, 99)
            .When(x => x.PlacementPosition.HasValue);
        RuleFor(x => x.PlacementPosition)
            .Null()
            .When(x => x.Round != FloorballPlayoffRound.PlacementGame)
            .WithMessage("Only a placement game has a placing");
    }
}
