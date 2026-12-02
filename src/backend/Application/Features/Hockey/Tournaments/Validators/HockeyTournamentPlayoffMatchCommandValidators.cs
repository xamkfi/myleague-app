using Application.Features.Hockey.Tournaments.Commands;
using Application.Features.Hockey.Tournaments.Queries;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using FluentValidation;

namespace Application.Features.Hockey.Tournaments.Validators;

/// <summary>
/// Validator for <see cref="SetHockeyTournamentStartRequirementsCommand"/>.
/// </summary>
public class SetHockeyTournamentStartRequirementsCommandValidator : AbstractValidator<SetHockeyTournamentStartRequirementsCommand>
{
    public SetHockeyTournamentStartRequirementsCommandValidator()
    {
        RuleFor(x => x.TournamentId).NotEmpty().WithMessage("Tournament ID is required");
    }
}

/// <summary>
/// Validator for <see cref="HockeyPlayoffMatchInput"/>.
/// </summary>
public class HockeyPlayoffMatchInputValidator : AbstractValidator<HockeyPlayoffMatchInput>
{
    public HockeyPlayoffMatchInputValidator()
    {
        RuleFor(x => x.Round).IsInEnum().WithMessage("Playoff round is required");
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
        RuleFor(x => x.NextMatchSlot)
            .Must(slot => slot is null or HockeyTeamSlot.Home or HockeyTeamSlot.Away)
            .WithMessage("Next match slot must be Home or Away");
        RuleFor(x => x.PlacementPosition)
            .InclusiveBetween(1, 99)
            .When(x => x.PlacementPosition.HasValue);
        RuleFor(x => x.PlacementPosition)
            .Null()
            .When(x => x.Round != HockeyPlayoffRound.PlacementGame)
            .WithMessage("Only a placement game has a placing");
    }
}

/// <summary>
/// Validator for <see cref="CreateHockeyTournamentPlayoffMatchCommand"/>.
/// </summary>
public class CreateHockeyTournamentPlayoffMatchCommandValidator : AbstractValidator<CreateHockeyTournamentPlayoffMatchCommand>
{
    public CreateHockeyTournamentPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.TournamentId).NotEmpty();
        RuleFor(x => x.Match).NotNull().SetValidator(new HockeyPlayoffMatchInputValidator());
    }
}

/// <summary>
/// Validator for <see cref="UpdateHockeyTournamentPlayoffMatchCommand"/>.
/// </summary>
public class UpdateHockeyTournamentPlayoffMatchCommandValidator : AbstractValidator<UpdateHockeyTournamentPlayoffMatchCommand>
{
    public UpdateHockeyTournamentPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.TournamentId).NotEmpty();
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.Match).NotNull().SetValidator(new HockeyPlayoffMatchInputValidator());
    }
}

/// <summary>
/// Validator for <see cref="GetHockeyTournamentPlayoffBracketQuery"/>.
/// </summary>
public class GetHockeyTournamentPlayoffBracketQueryValidator : AbstractValidator<GetHockeyTournamentPlayoffBracketQuery>
{
    public GetHockeyTournamentPlayoffBracketQueryValidator()
    {
        RuleFor(x => x.TournamentId).NotEmpty().WithMessage("Tournament ID is required");
    }
}

/// <summary>
/// Validator for <see cref="ConvertHockeyMatchToPlayoffMatchCommand"/>.
/// </summary>
public class ConvertHockeyMatchToPlayoffMatchCommandValidator : AbstractValidator<ConvertHockeyMatchToPlayoffMatchCommand>
{
    public ConvertHockeyMatchToPlayoffMatchCommandValidator()
    {
        RuleFor(x => x.TournamentId).NotEmpty();
        RuleFor(x => x.MatchId).NotEmpty();
        RuleFor(x => x.Round).IsInEnum().WithMessage("Playoff round is required");
        RuleFor(x => x.Order).InclusiveBetween(0, 63).WithMessage("Order must be between 0 and 63");
        RuleFor(x => x.Label).MaximumLength(100);
        RuleFor(x => x.PlacementPosition)
            .InclusiveBetween(1, 99)
            .When(x => x.PlacementPosition.HasValue);
        RuleFor(x => x.PlacementPosition)
            .Null()
            .When(x => x.Round != HockeyPlayoffRound.PlacementGame)
            .WithMessage("Only a placement game has a placing");
    }
}
