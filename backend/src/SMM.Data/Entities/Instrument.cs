namespace SMM.Data.Entities;

public class Instrument
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public ICollection<UserInstrument> UserInstruments { get; set; } = new List<UserInstrument>();
}
