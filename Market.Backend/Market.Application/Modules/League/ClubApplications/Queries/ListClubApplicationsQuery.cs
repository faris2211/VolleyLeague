using Market.Domain.Entities.League;

namespace Market.Application.Modules.League.ClubApplications.Queries;

public sealed record AdminClubApplicationDto(int Id, ClubApplicationDto Application);

public sealed class ListClubApplicationsQuery : BasePagedQuery<AdminClubApplicationDto>
{
    public string? Search { get; init; }
    public ClubApplicationStatus? Status { get; init; }
}

public sealed class ListClubApplicationsQueryValidator : AbstractValidator<ListClubApplicationsQuery>
{
    public ListClubApplicationsQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(ClubEntity.NameMaxLength)
            .WithMessage("Pretraga može sadržavati najviše {MaxLength} znakova.");
        RuleFor(x => x.Status).IsInEnum().WithMessage("Odaberite važeći status prijave.");
    }
}

public sealed class ListClubApplicationsQueryHandler(IAppDbContext db)
    : IRequestHandler<ListClubApplicationsQuery, PageResult<AdminClubApplicationDto>>
{
    public Task<PageResult<AdminClubApplicationDto>> Handle(ListClubApplicationsQuery request, CancellationToken ct)
    {
        var query = db.ClubApplications.AsNoTracking();

        if (request.Status is { } status)
            query = query.Where(x => x.Status == status);

        var search = request.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(x => x.Club.Name.ToLower().Contains(search) ||
                                     x.Club.City.ToLower().Contains(search));
        }

        var projected = query.OrderBy(x => x.SubmittedAtUtc).ThenBy(x => x.Id)
            .Select(x => new AdminClubApplicationDto(x.Id, new ClubApplicationDto(
                x.Club.Name, x.Club.City, x.Status, x.SubmittedAtUtc, x.DecidedAtUtc, x.DecisionNote, x.Version)));

        return PageResult<AdminClubApplicationDto>.FromQueryableAsync(projected, request.Paging, ct);
    }
}
