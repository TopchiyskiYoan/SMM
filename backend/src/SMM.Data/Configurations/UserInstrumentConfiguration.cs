using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SMM.Data.Entities;

namespace SMM.Data.Configurations;

public class UserInstrumentConfiguration : IEntityTypeConfiguration<UserInstrument>
{
    public void Configure(EntityTypeBuilder<UserInstrument> builder)
    {
        builder.HasKey(ui => new { ui.UserProfileId, ui.InstrumentId });

        builder.HasOne(ui => ui.UserProfile)
            .WithMany(p => p.Instruments)
            .HasForeignKey(ui => ui.UserProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ui => ui.Instrument)
            .WithMany(i => i.UserInstruments)
            .HasForeignKey(ui => ui.InstrumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
