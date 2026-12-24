using Market.Domain.Entities.Identity;

namespace Market.Domain.Entities.League;

public sealed class ClubEntity
{
    public const int NameMaxLength = 150;
    public const int CityMaxLength = 100;

    public int Id { get; set; }
    public int CoachUserId { get; set; }
    public MarketUserEntity CoachUser { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
}
