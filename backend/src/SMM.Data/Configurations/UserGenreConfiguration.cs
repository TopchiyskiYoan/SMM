using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SMM.Data.Entities;

namespace SMM.Data.Configurations;

public class UserGenreConfiguration : IEntityTypeConfiguration<UserGenre>
{
    public void Configure(EntityTypeBuilder<UserGenre> builder)
    {
        builder.HasKey(ug => new { ug.UserProfileId, ug.GenreId });

        builder.HasOne(ug => ug.UserProfile)
            .WithMany(p => p.Genres)
            .HasForeignKey(ug => ug.UserProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ug => ug.Genre)
            .WithMany(g => g.UserGenres)
            .HasForeignKey(ug => ug.GenreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
