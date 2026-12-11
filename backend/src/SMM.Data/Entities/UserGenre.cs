namespace SMM.Data.Entities;

/// <summary>Genre on a user profile. Composite key (UserProfileId, GenreId).</summary>
public class UserGenre
{
    public Guid UserProfileId { get; set; }

    public UserProfile UserProfile { get; set; } = null!;

    public int GenreId { get; set; }

    public Genre Genre { get; set; } = null!;
}
