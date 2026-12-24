using Market.Domain.Entities.League;

namespace Market.Application.Modules.League.ClubApplications.Commands;

public sealed class SubmitClubApplicationCommandHandler(IAppDbContext db, IAppCurrentUser currentUser, TimeProvider clock)
    : IRequestHandler<SubmitClubApplicationCommand, ClubApplicationDto>
{
    private const string StaleApplicationMessage = "Prijava je u međuvremenu izmijenjena. Osvježite prikaz i pokušajte ponovo.";

    public async Task<ClubApplicationDto> Handle(SubmitClubApplicationCommand request, CancellationToken ct)
    {
        var coachId = currentUser.UserId ?? throw new MarketUnauthorizedException("Prijavite se za pristup prijavi kluba.");
        var application = await db.ClubApplications
            .Include(x => x.Club)
            .SingleOrDefaultAsync(x => x.Club.CoachUserId == coachId, ct);

        if (request.IsResubmission)
        {
            if (application is null)
                throw new MarketNotFoundException("Prijava vašeg kluba nije pronađena.");

            if (application.Status != ClubApplicationStatus.ReturnedForCorrection)
                throw new MarketConflictException("Ponovo možete poslati samo prijavu vraćenu na doradu.");

            if (!application.Version.AsSpan().SequenceEqual(request.Version))
                throw new MarketConflictException(StaleApplicationMessage);
        }
        else
        {
            if (application is not null)
                throw new MarketConflictException("Već ste podnijeli prijavu kluba. Osvježite prikaz da vidite njen status.");

            application = new ClubApplicationEntity { Club = new ClubEntity { CoachUserId = coachId } };
            db.ClubApplications.Add(application);
        }

        if (await db.Clubs.AnyAsync(x => x.Name == request.Name && x.CoachUserId != coachId, ct))
            throw new MarketConflictException("Klub s tim nazivom već postoji.");

        application.Club.Name = request.Name;
        application.Club.City = request.City;
        application.Status = ClubApplicationStatus.Submitted;
        application.SubmittedAtUtc = clock.GetUtcNow().UtcDateTime;
        application.DecidedAtUtc = null;
        application.DecisionNote = null;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new MarketConflictException(StaleApplicationMessage);
        }

        return ClubApplicationDto.FromEntity(application);
    }
}
