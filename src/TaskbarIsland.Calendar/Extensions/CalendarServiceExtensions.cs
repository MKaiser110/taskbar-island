using System.Net.Http;

using Microsoft.Extensions.DependencyInjection;

using TaskbarIsland.Calendar.Cache;
using TaskbarIsland.Calendar.Interfaces;
using TaskbarIsland.Calendar.Services;

namespace TaskbarIsland.Calendar;

public static class CalendarServiceExtensions
{
    public static IServiceCollection AddCalendarServices(this IServiceCollection services)
    {
        services.AddHttpClient<CalDavService>(client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("TaskbarIsland/1.0");
        });

        services.AddSingleton<ICredentialManagerService, DpapiCredentialManager>();
        services.AddSingleton<ICalendarCache, CalendarCache>();
        services.AddSingleton<ICalendarService, CalDavService>();
        services.AddHostedService<CalendarSyncService>();

        return services;
    }
}