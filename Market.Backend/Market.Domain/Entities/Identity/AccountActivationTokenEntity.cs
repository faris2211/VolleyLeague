using Market.Domain.Common;

namespace Market.Domain.Entities.Identity;

public sealed class AccountActivationTokenEntity : BaseEntity
{
    public const int TokenHashMaxLength = 64;

    public int UserId { get; set; }
    public MarketUserEntity User { get; set; } = default!;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }
}
