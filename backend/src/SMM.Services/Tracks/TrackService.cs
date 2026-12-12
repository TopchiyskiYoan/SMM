using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SMM.Data;
using SMM.Data.Entities;
using SMM.Data.Enums;
using SMM.Services.Exceptions;
using SMM.Services.Files;

namespace SMM.Services.Tracks;

public class TrackService(SmmDbContext db, IFileStorage storage) : ITrackService
{
    private static readonly Expression<Func<Track, TrackDto>> ToDto = t => new TrackDto(
        t.Id,
        t.Title,
        t.Description,
        t.IsDemo,
        t.AudioUrl,
        t.CoverImageUrl,
        t.CreatedAt,
        new TrackOwnerDto(t.UserId, t.User.Profile!.DisplayName, t.User.Profile.ProfilePictureUrl));

    public async Task<IReadOnlyList<TrackDto>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await VisibleTracks()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

    public async Task<TrackDto> GetAsync(Guid trackId, CancellationToken cancellationToken = default) =>
        await VisibleTracks()
            .Where(t => t.Id == trackId)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Track not found.");

    public async Task<TrackDto> CreateAsync(Guid userId, CreateTrackRequest request, FileUpload audio, FileUpload? cover)
    {
        var audioExtension = FileValidator.ValidateAudio(audio, "Audio");
        var coverExtension = cover is null ? null : FileValidator.ValidateImage(cover, "Cover");

        var saved = new List<(string Folder, string Name)>();
        try
        {
            var audioName = await storage.SaveAsync(audio.Content, MediaFolders.Audio, audioExtension);
            saved.Add((MediaFolders.Audio, audioName));

            string? coverUrl = null;
            if (cover is not null)
            {
                var coverName = await storage.SaveAsync(cover.Content, MediaFolders.Covers, coverExtension!);
                saved.Add((MediaFolders.Covers, coverName));
                coverUrl = MediaFolders.ToUrl(MediaFolders.Covers, coverName);
            }

            var track = new Track
            {
                UserId = userId,
                Title = request.Title.Trim(),
                Description = request.Description.TrimToNull(),
                IsDemo = request.IsDemo,
                AudioUrl = MediaFolders.ToUrl(MediaFolders.Audio, audioName),
                CoverImageUrl = coverUrl,
            };

            db.Tracks.Add(track);
            await db.SaveChangesAsync();

            return await GetAsync(track.Id);
        }
        catch
        {
            foreach (var (folder, name) in saved)
            {
                await storage.DeleteAsync(folder, name);
            }

            throw;
        }
    }

    public async Task<TrackDto> UpdateAsync(Guid userId, Guid trackId, UpdateTrackRequest request, FileUpload? cover)
    {
        var coverExtension = cover is null ? null : FileValidator.ValidateImage(cover, "Cover");

        var track = await FindAsync(trackId);
        if (track.UserId != userId)
        {
            throw new ForbiddenException("You can only edit your own tracks.");
        }

        track.Title = request.Title.Trim();
        track.Description = request.Description.TrimToNull();
        track.IsDemo = request.IsDemo;

        var previousCover = track.CoverImageUrl;
        string? newCoverName = null;

        if (cover is not null)
        {
            newCoverName = await storage.SaveAsync(cover.Content, MediaFolders.Covers, coverExtension!);
            track.CoverImageUrl = MediaFolders.ToUrl(MediaFolders.Covers, newCoverName);
        }
        else if (request.RemoveCover)
        {
            track.CoverImageUrl = null;
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            if (newCoverName is not null)
            {
                await storage.DeleteAsync(MediaFolders.Covers, newCoverName);
            }

            throw;
        }

        if (previousCover != track.CoverImageUrl)
        {
            await storage.DeleteByUrlAsync(previousCover);
        }

        return await GetAsync(trackId);
    }

    public async Task DeleteAsync(Guid userId, bool isAdministrator, Guid trackId)
    {
        var track = await FindAsync(trackId);
        if (track.UserId != userId && !isAdministrator)
        {
            throw new ForbiddenException("You can only delete your own tracks.");
        }

        db.Tracks.Remove(track);
        await db.SaveChangesAsync();

        await storage.DeleteByUrlAsync(track.AudioUrl);
        await storage.DeleteByUrlAsync(track.CoverImageUrl);
    }

    private IQueryable<Track> VisibleTracks() =>
        db.Tracks.AsNoTracking().Where(t => t.User.AccountStatus == AccountStatus.Active);

    private async Task<Track> FindAsync(Guid trackId) =>
        await db.Tracks.FirstOrDefaultAsync(t => t.Id == trackId)
        ?? throw new NotFoundException("Track not found.");
}
