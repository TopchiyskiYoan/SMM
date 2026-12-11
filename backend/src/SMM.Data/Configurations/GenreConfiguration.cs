using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SMM.Data.Entities;
using Limits = SMM.Data.Constants.DataConstants;

namespace SMM.Data.Configurations;

public class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    private static readonly string[] Names =
    [
        "Alternative", "Blues", "Classical", "Country", "Drum & Bass",
        "Electronic", "Folk", "Funk", "Hip-Hop", "House",
        "Indie", "Jazz", "Latin", "Metal", "Pop",
        "Punk", "R&B", "Reggae", "Rock", "Techno",
    ];

    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.Property(g => g.Name).IsRequired().HasMaxLength(Limits.Genre.NameMaxLength);
        builder.HasIndex(g => g.Name).IsUnique();

        builder.HasData(Names.Select((name, index) => new Genre { Id = index + 1, Name = name }));
    }
}
