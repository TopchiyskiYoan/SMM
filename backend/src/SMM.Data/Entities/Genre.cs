namespace SMM.Data.Entities;

public class Genre
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public ICollection<UserGenre> UserGenres { get; set; } = new List<UserGenre>();
}
