using Microsoft.Extensions.DependencyInjection;

namespace TaskbarIsland.Dock;

public static class DockServiceExtensions
{
    public static IServiceCollection AddDockServices(this IServiceCollection services)
    {
        services.AddSingleton<Services.AppBarWindowService>();
        services.AddSingleton<Services.RunningAppsService>();
        services.AddSingleton<Services.IconCacheService>();
        services.AddSingleton<Services.WpfAnimationService>();
        services.AddSingleton<Services.DragDropService>();
        services.AddSingleton<ViewModels.DockViewModel>();
        services.AddSingleton<DockWindow>();
        return services;
    }
}