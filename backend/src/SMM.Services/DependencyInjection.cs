using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SMM.Services.Accounts;
using SMM.Services.Files;
using SMM.Services.Lookups;
using SMM.Services.Profiles;
using SMM.Services.Tracks;

namespace SMM.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ITrackService, TrackService>();

        return services;
    }
}
