using Microsoft.Extensions.DependencyInjection;

namespace TaskbarIsland.Widgets;

public static class WidgetServiceExtensions
{
    public static IServiceCollection AddWidgetServices(this IServiceCollection services)
    {
        services.AddSingleton<WidgetHost.WidgetHostService>();
        return services;
    }
}