namespace SMM.Data.Seeding;

public class SeedOptions
{
    public const string SectionName = "Seed";

    public string? AdminPassword { get; set; }

    public string? DemoPassword { get; set; }
}
