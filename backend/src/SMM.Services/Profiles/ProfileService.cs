using Microsoft.EntityFrameworkCore;
using SMM.Data;
using SMM.Data.Constants;
using SMM.Data.Entities;
using SMM.Data.Enums;
using SMM.Services.Exceptions;
using SMM.Services.Files;
using SMM.Services.Lookups;
using Limits = SMM.Data.Constants.DataConstants;

namespace SMM.Services.Profiles;

public class ProfileService(SmmDbContext db, IFileStorage storage) : IProfileService
{
    public async Task<ProfileDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await db.UserProfiles
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.User.AccountStatus == AccountStatus.Active)
            .Select(p => new ProfileDto(
                p.UserId,
                p.DisplayName,
                p.Biography,
                p.Country,
                p.City,
                p.ProfilePictureUrl,
                db.UserRoles
                    .Where(ur => ur.UserId == p.UserId)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .FirstOrDefault() ?? string.Empty,
                p.VerificationStatus == VerificationStatus.Verified,
                p.Genres.OrderBy(g => g.Genre.Name).Select(g => new LookupItemDto(g.GenreId, g.Genre.Name)).ToList(),
                p.Instruments.OrderBy(i => i.Instrument.Name).Select(i => new LookupItemDto(i.InstrumentId, i.Instrument.Name)).ToList(),
                p.User.Tracks.Count,
                p.User.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Profile not found.");
    }

    public async Task<ProfileDto> UpdateAsync(Guid userId, UpdateProfileRequest request)
    {
        var genreIds = request.GenreIds.Distinct().ToList();
        var instrumentIds = request.InstrumentIds.Distinct().ToList();

        await ValidateIdsAsync(genreIds, db.Genres.Select(g => g.Id), Limits.UserProfile.MaxGenres, nameof(request.GenreIds), "genres");
        await ValidateIdsAsync(instrumentIds, db.Instruments.Select(i => i.Id), Limits.UserProfile.MaxInstruments, nameof(request.InstrumentIds), "instruments");

        var profile = await LoadProfileAsync(userId, includeTags: true);

        profile.DisplayName = request.DisplayName.Trim();
        profile.Biography = request.Biography.TrimToNull();
        profile.Country = request.Country.TrimToNull();
        profile.City = request.City.TrimToNull();

        profile.Genres.Clear();
        foreach (var id in genreIds)
        {
            profile.Genres.Add(new UserGenre { GenreId = id });
        }

        profile.Instruments.Clear();
        foreach (var id in instrumentIds)
        {
            profile.Instruments.Add(new UserInstrument { InstrumentId = id });
        }

        await db.SaveChangesAsync();

        return await GetAsync(userId);
    }

    public async Task<ProfileDto> SetPictureAsync(Guid userId, FileUpload file)
    {
        var extension = FileValidator.ValidateImage(file, "File");
        var profile = await LoadProfileAsync(userId);

        var fileName = await storage.SaveAsync(file.Content, MediaFolders.Avatars, extension);
        var previousUrl = profile.ProfilePictureUrl;
        profile.ProfilePictureUrl = MediaFolders.ToUrl(MediaFolders.Avatars, fileName);

        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            await storage.DeleteAsync(MediaFolders.Avatars, fileName);
            throw;
        }

        await storage.DeleteByUrlAsync(previousUrl);

        return await GetAsync(userId);
    }

    public async Task RemovePictureAsync(Guid userId)
    {
        var profile = await LoadProfileAsync(userId);
        var previousUrl = profile.ProfilePictureUrl;

        profile.ProfilePictureUrl = null;
        await db.SaveChangesAsync();

        await storage.DeleteByUrlAsync(previousUrl);
    }

    public async Task<PagedResult<ProfileSummaryDto>> SearchAsync(ProfileSearchQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, ProfileSearchQuery.MaxPageSize);

        var profiles = db.UserProfiles
            .AsNoTracking()
            .Where(p => p.User.AccountStatus == AccountStatus.Active)
            .Select(p => new
            {
                Profile = p,
                Role = db.UserRoles
                    .Where(ur => ur.UserId == p.UserId)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .FirstOrDefault(),
            })
            .Where(x => x.Role != RoleNames.Administrator);

        var text = query.Query.TrimToNull()?.ToLower();
        if (text is not null)
        {
            profiles = profiles.Where(x => x.Profile.DisplayName.ToLower().Contains(text));
        }

        var city = query.City.TrimToNull()?.ToLower();
        if (city is not null)
        {
            profiles = profiles.Where(x => x.Profile.City != null && x.Profile.City.ToLower().Contains(city));
        }

        if (query.GenreId is { } genreId)
        {
            profiles = profiles.Where(x => x.Profile.Genres.Any(g => g.GenreId == genreId));
        }

        if (query.InstrumentId is { } instrumentId)
        {
            profiles = profiles.Where(x => x.Profile.Instruments.Any(i => i.InstrumentId == instrumentId));
        }

        if (query.Role.TrimToNull() is { } role)
        {
            profiles = profiles.Where(x => x.Role == role);
        }

        var total = await profiles.CountAsync(cancellationToken);

        var items = await profiles
            .OrderBy(x => x.Profile.DisplayName)
            .ThenBy(x => x.Profile.UserId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ProfileSummaryDto(
                x.Profile.UserId,
                x.Profile.DisplayName,
                x.Profile.City,
                x.Profile.Country,
                x.Profile.ProfilePictureUrl,
                x.Role ?? string.Empty,
                x.Profile.Genres.OrderBy(g => g.Genre.Name).Select(g => g.Genre.Name).ToList(),
                x.Profile.Instruments.OrderBy(i => i.Instrument.Name).Select(i => i.Instrument.Name).ToList()))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProfileSummaryDto>(items, page, pageSize, total);
    }

    private async Task<UserProfile> LoadProfileAsync(Guid userId, bool includeTags = false)
    {
        IQueryable<UserProfile> query = db.UserProfiles;
        if (includeTags)
        {
            query = query.Include(p => p.Genres).Include(p => p.Instruments);
        }

        return await query.FirstOrDefaultAsync(p => p.UserId == userId)
            ?? throw new NotFoundException("Profile not found.");
    }


    private static async Task ValidateIdsAsync(List<int> ids, IQueryable<int> existing, int max, string field, string label)
    {
        if (ids.Count > max)
        {
            throw new ServiceValidationException(field, $"Choose at most {max} {label}.");
        }

        var found = await existing.CountAsync(id => ids.Contains(id));
        if (found != ids.Count)
        {
            throw new ServiceValidationException(field, $"One or more selected {label} do not exist.");
        }
    }
}
