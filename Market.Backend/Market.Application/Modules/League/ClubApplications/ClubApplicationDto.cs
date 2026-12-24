using Market.Domain.Entities.League;

namespace Market.Application.Modules.League.ClubApplications;

public sealed record ClubApplicationDto(
    string Name,
    string City,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ClubApplicationStatus>))]
    ClubApplicationStatus Status,
    DateTime SubmittedAtUtc,
    DateTime? DecidedAtUtc,
    string? DecisionNote,
    byte[] Version)
{
    internal static ClubApplicationDto FromEntity(ClubApplicationEntity application) => new(
        application.Club.Name,
        application.Club.City,
        application.Status,
        application.SubmittedAtUtc,
        application.DecidedAtUtc,
        application.DecisionNote,
        application.Version);
}
