namespace SMM.Data.Entities;

/// <summary>Instrument on a user profile. Composite key (UserProfileId, InstrumentId).</summary>
public class UserInstrument
{
    public Guid UserProfileId { get; set; }

    public UserProfile UserProfile { get; set; } = null!;

    public int InstrumentId { get; set; }

    public Instrument Instrument { get; set; } = null!;
}
