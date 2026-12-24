using Market.Domain.Entities.League;

namespace Market.Application.Modules.League.ClubApplications.Commands;

public sealed record SubmitClubApplicationCommand(string Name, string City, bool IsResubmission, byte[]? Version)
    : IRequest<ClubApplicationDto>;

public sealed class SubmitClubApplicationCommandValidator : AbstractValidator<SubmitClubApplicationCommand>
{
    public SubmitClubApplicationCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Unesite naziv kluba.")
            .MaximumLength(ClubEntity.NameMaxLength).WithMessage("Naziv kluba može sadržavati najviše {MaxLength} znakova.");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("Unesite grad.")
            .MaximumLength(ClubEntity.CityMaxLength).WithMessage("Grad može sadržavati najviše {MaxLength} znakova.");

        RuleFor(x => x.Version)
            .Must(version => version is { Length: 8 }).WithMessage("Osvježite prijavu prije ponovnog slanja.")
            .When(x => x.IsResubmission);
    }
}
