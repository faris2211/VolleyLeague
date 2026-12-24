using Market.Domain.Entities.League;

namespace Market.Application.Modules.League.ClubApplications.Commands;

public sealed class ReviewClubApplicationCommandHandler(IAppDbContext db, TimeProvider clock)
    : IRequestHandler<ReviewClubApplicationCommand>
{
    private const string StaleApplicationMessage = "Prijava je u međuvremenu izmijenjena. Osvježite listu prijava.";

    public async Task Handle(ReviewClubApplicationCommand request, CancellationToken ct)
    {
        var application = await db.ClubApplications.SingleOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException("Prijava kluba nije pronađena.");

        if (application.Status != ClubApplicationStatus.Submitted)
            throw new MarketConflictException("Obraditi možete samo podnesenu prijavu. Osvježite listu prijava.");

        if (!application.Version.AsSpan().SequenceEqual(request.Version))
            throw new MarketConflictException(StaleApplicationMessage);

        application.Status = request.Decision;
        application.DecidedAtUtc = clock.GetUtcNow().UtcDateTime;
        application.DecisionNote = string.IsNullOrWhiteSpace(request.DecisionNote) ? null : request.DecisionNote.Trim();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new MarketConflictException(StaleApplicationMessage);
        }
    }
}
