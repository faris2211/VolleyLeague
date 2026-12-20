namespace Market.Infrastructure.Database.Configurations.Identity;

public sealed class AccountActivationTokenEntityConfiguration : IEntityTypeConfiguration<AccountActivationTokenEntity>
{
    public void Configure(EntityTypeBuilder<AccountActivationTokenEntity> builder)
    {
        builder.ToTable("AccountActivationTokens");
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.Property(x => x.TokenHash)
            .IsRequired()
            .HasMaxLength(AccountActivationTokenEntity.TokenHashMaxLength)
            .IsConcurrencyToken();
        builder.Property(x => x.UsedAtUtc).IsConcurrencyToken();
        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
