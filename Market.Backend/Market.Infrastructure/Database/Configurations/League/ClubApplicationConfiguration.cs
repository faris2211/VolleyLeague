using Market.Domain.Entities.League;

namespace Market.Infrastructure.Database.Configurations.League;

public sealed class ClubApplicationConfiguration : IEntityTypeConfiguration<ClubApplicationEntity>
{
    public void Configure(EntityTypeBuilder<ClubApplicationEntity> builder)
    {
        builder.ToTable("ClubApplications");
        builder.Property(x => x.DecisionNote).HasMaxLength(ClubApplicationEntity.DecisionNoteMaxLength);
        builder.Property(x => x.Version).IsRowVersion();
        builder.HasOne(x => x.Club).WithOne()
            .HasForeignKey<ClubApplicationEntity>(x => x.ClubId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
