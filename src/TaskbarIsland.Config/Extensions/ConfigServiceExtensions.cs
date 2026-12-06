using Microsoft.Extensions.DependencyInjection;

namespace TaskbarIsland.Config;

public static class ConfigServiceExtensions
{
    public static IServiceCollection AddConfigService(this IServiceCollection services)
    {
        services.AddSingleton<IConfigService, ConfigService>();
        return services;
    }
}