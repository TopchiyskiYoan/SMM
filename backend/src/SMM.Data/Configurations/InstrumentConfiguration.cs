using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SMM.Data.Entities;
using Limits = SMM.Data.Constants.DataConstants;

namespace SMM.Data.Configurations;

public class InstrumentConfiguration : IEntityTypeConfiguration<Instrument>
{
    private static readonly string[] Names =
    [
        "Acoustic Guitar", "Bass Guitar", "Cello", "Clarinet", "DJ Controller",
        "Drums", "Electric Guitar", "Flute", "Harmonica", "Keyboard",
        "Percussion", "Piano", "Saxophone", "Synthesizer", "Trombone",
        "Trumpet", "Turntables", "Ukulele", "Violin", "Vocals",
    ];

    public void Configure(EntityTypeBuilder<Instrument> builder)
    {
        builder.Property(i => i.Name).IsRequired().HasMaxLength(Limits.Instrument.NameMaxLength);
        builder.HasIndex(i => i.Name).IsUnique();

        builder.HasData(Names.Select((name, index) => new Instrument { Id = index + 1, Name = name }));
    }
}
