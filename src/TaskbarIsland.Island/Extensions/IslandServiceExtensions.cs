using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Island.Islands;
using TaskbarIsland.Island.Services;

namespace TaskbarIsland.Island.Extensions;

public static class IslandServiceExtensions
{
    public static IServiceCollection AddIslandServices(this IServiceCollection services)
    {
        services.AddOptions<IslandConfig>()
            .BindConfiguration("Island")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IIslandService, IslandService>();
        services.AddSingleton<ICompositionAnimationService, CompositionAnimationService>();
        services.AddSingleton<IFullscreenDetector, FullscreenDetector>();
        services.AddSingleton<IGameModeService, GameModeService>();
        services.AddSingleton<IFlickUpDetector, FlickUpDetector>();
        services.AddSingleton<IHotkeyListener, HotkeyListener>();
        services.AddSingleton<IIslandModuleRegistry, IslandModuleRegistry>();
        services.AddSingleton<IslandOverlayWindow>();

        services.AddHostedService<IslandHostedService>();

        return services;
    }
}

internal sealed class IslandHostedService : IHostedService
{
    private readonly IIslandService _islandService;
    private readonly ILogger<IslandHostedService> _logger;

    public IslandHostedService(IIslandService islandService, ILogger<IslandHostedService> logger)
    {
        _islandService = islandService;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Island hosted service starting");
        await _islandService.StartAsync();
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Island hosted service stopping");
        await _islandService.StopAsync();
    }
}