using Application.Features.Football.Tournaments.Commands;
using Domain.Enums.Football;
using FluentValidation;

namespace Application.Features.Football.Tournaments.Validators;

/// <summary>
/// Validator for <see cref="FootballPlayoffMatchInput"/>.
/// </summary>
public class FootballPlayoffMatchInputValidator : AbstractValidator<FootballPlayoffMatchInput>
{
    public FootballPlayoffMatchInputValidator()
    {
        RuleFor(x => x.Round).IsInEnum().NotEqual(FootballPlayoffRound.None).WithMessage("Playoff round is required");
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
            .When(x => x.Round != FootballPlayoffRound.PlacementGame)
            .WithMessage("Only a placement game has a placing");
    }
}

/// <summary>
/// Validator for <see cref="CreateFootballTournamentPlayoffMatchCommand"/>.
/// </summary>
public class CreateFootballTournamentPlayoffMatchCommandValidator : AbstractValidator<CreateFootballTournamentPlayoffMatchCommand>
{
    public CreateFootballTournamentPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty();
        RuleFor(x => x.Match).NotNull().SetValidator(new FootballPlayoffMatchInputValidator());
    }
}

/// <summary>
/// Validator for <see cref="UpdateFootballTournamentPlayoffMatchCommand"/>.
/// </summary>
public class UpdateFootballTournamentPlayoffMatchCommandValidator : AbstractValidator<UpdateFootballTournamentPlayoffMatchCommand>
{
    public UpdateFootballTournamentPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty();
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.Match).NotNull().SetValidator(new FootballPlayoffMatchInputValidator());
    }
}

/// <summary>
/// Validator for <see cref="ConvertFootballMatchToPlayoffMatchCommand"/>.
/// </summary>
public class ConvertFootballMatchToPlayoffMatchCommandValidator : AbstractValidator<ConvertFootballMatchToPlayoffMatchCommand>
{
    public ConvertFootballMatchToPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.CompetitionId).NotEmpty();
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.Round).IsInEnum().NotEqual(FootballPlayoffRound.None).WithMessage("Playoff round is required");
        RuleFor(x => x.Order).InclusiveBetween(0, 63).WithMessage("Order must be between 0 and 63");
        RuleFor(x => x.Label).MaximumLength(100);
        RuleFor(x => x.PlacementPosition)
            .InclusiveBetween(1, 99)
            .When(x => x.PlacementPosition.HasValue);
        RuleFor(x => x.PlacementPosition)
            .Null()
            .When(x => x.Round != FootballPlayoffRound.PlacementGame)
            .WithMessage("Only a placement game has a placing");
    }
}
