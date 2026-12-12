namespace SMM.Services.Tracks;

public class UpdateTrackRequest : CreateTrackRequest
{
    public bool RemoveCover { get; set; }
}
