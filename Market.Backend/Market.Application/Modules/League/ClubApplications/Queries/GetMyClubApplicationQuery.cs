namespace Market.Application.Modules.League.ClubApplications.Queries;

public sealed record GetMyClubApplicationQuery : IRequest<ClubApplicationDto?>;

public sealed class GetMyClubApplicationQueryHandler(IAppDbContext db, IAppCurrentUser currentUser)
    : IRequestHandler<GetMyClubApplicationQuery, ClubApplicationDto?>
{
    public async Task<ClubApplicationDto?> Handle(GetMyClubApplicationQuery request, CancellationToken ct)
    {
        var coachId = currentUser.UserId ?? throw new MarketUnauthorizedException("Prijavite se za pristup prijavi kluba.");
        var application = await db.ClubApplications.AsNoTracking()
            .Include(x => x.Club)
            .SingleOrDefaultAsync(x => x.Club.CoachUserId == coachId, ct);

        return application is null ? null : ClubApplicationDto.FromEntity(application);
    }
}
