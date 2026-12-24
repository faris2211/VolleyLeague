namespace Market.Domain.Entities.League;

public sealed class ClubApplicationEntity
{
    public const int DecisionNoteMaxLength = 1000;

    public int Id { get; set; }
    public int ClubId { get; set; }
    public ClubEntity Club { get; set; } = null!;
    public ClubApplicationStatus Status { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNote { get; set; }
    public byte[] Version { get; set; } = [];
}
