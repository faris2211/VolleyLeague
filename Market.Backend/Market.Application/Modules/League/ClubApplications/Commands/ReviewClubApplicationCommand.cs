using Market.Domain.Entities.League;

namespace Market.Application.Modules.League.ClubApplications.Commands;

public sealed record ReviewClubApplicationCommand(
    int Id,
    ClubApplicationStatus Decision,
    string? DecisionNote,
    byte[]? Version) : IRequest;

public sealed class ReviewClubApplicationCommandValidator : AbstractValidator<ReviewClubApplicationCommand>
{
    public ReviewClubApplicationCommandValidator()
    {
        RuleFor(x => x.Decision)
            .Must(status => status is ClubApplicationStatus.Approved or
                ClubApplicationStatus.ReturnedForCorrection or ClubApplicationStatus.Rejected)
            .WithMessage("Odaberite odluku o prijavi.");

        RuleFor(x => x.DecisionNote)
            .MaximumLength(ClubApplicationEntity.DecisionNoteMaxLength)
            .WithMessage("Obrazloženje može sadržavati najviše {MaxLength} znakova.");

        RuleFor(x => x.DecisionNote)
            .NotEmpty().WithMessage("Unesite obrazloženje odluke.")
            .When(x => x.Decision is ClubApplicationStatus.ReturnedForCorrection or ClubApplicationStatus.Rejected);

        RuleFor(x => x.Version)
            .Must(version => version is { Length: 8 }).WithMessage("Osvježite listu prijava prije obrade.");
    }
}
