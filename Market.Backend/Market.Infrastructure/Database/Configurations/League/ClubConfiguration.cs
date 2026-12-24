using Market.Domain.Entities.League;

namespace Market.Infrastructure.Database.Configurations.League;

public sealed class ClubConfiguration : IEntityTypeConfiguration<ClubEntity>
{
    public void Configure(EntityTypeBuilder<ClubEntity> builder)
    {
        builder.ToTable("Clubs");
        builder.Property(x => x.Name).HasMaxLength(ClubEntity.NameMaxLength);
        builder.Property(x => x.City).HasMaxLength(ClubEntity.CityMaxLength);
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasOne(x => x.CoachUser).WithOne()
            .HasForeignKey<ClubEntity>(x => x.CoachUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
