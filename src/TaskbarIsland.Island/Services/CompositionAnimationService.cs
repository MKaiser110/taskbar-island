using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Island.Models;

namespace TaskbarIsland.Island.Services;

public interface ICompositionAnimationService : IDisposable
{
    Task InitializeAsync(Window window);
    Task MorphToCompactAsync(double compactWidth, double compactHeight, double cornerRadius);
    Task MorphToExpandedAsync(double expandedWidth, double expandedHeight, double cornerRadius);
    Task FadeInAsync(double durationMs = 200);
    Task FadeOutAsync(double durationMs = 200);
    Task SetPositionAsync(double x, double y);
    Task SetSizeAsync(double width, double height);
    void UpdateAnimationParameters(AnimationParameters parameters);
    bool IsInitialized { get; }
}

public sealed class CompositionAnimationService : ICompositionAnimationService, IDisposable
{
    private readonly ILogger<CompositionAnimationService> _logger;
    private Window? _window;
    private AnimationParameters _parameters = AnimationParameters.Default;
    private bool _disposed;

    public bool IsInitialized => _window != null;

    public CompositionAnimationService(ILogger<CompositionAnimationService> logger)
    {
        _logger = logger;
    }

    public Task InitializeAsync(Window window)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(CompositionAnimationService));
        if (IsInitialized) return Task.CompletedTask;

        _window = window ?? throw new ArgumentNullException(nameof(window));
        _logger.LogDebug("CompositionAnimationService initialized (WPF fallback)");
        return Task.CompletedTask;
    }

    public async Task MorphToCompactAsync(double compactWidth, double compactHeight, double cornerRadius)
    {
        await MorphAsync(compactWidth, compactHeight, cornerRadius);
    }

    public async Task MorphToExpandedAsync(double expandedWidth, double expandedHeight, double cornerRadius)
    {
        await MorphAsync(expandedWidth, expandedHeight, cornerRadius);
    }

    private async Task MorphAsync(double targetWidth, double targetHeight, double targetCornerRadius)
    {
        if (!IsInitialized || _window == null) return;

        _logger.LogDebug("MorphAsync: targetWidth={Width}, targetHeight={Height}, cornerRadius={Radius}, duration={Duration}ms",
            targetWidth, targetHeight, targetCornerRadius, _parameters.DurationMs);

        var tcs = new TaskCompletionSource<bool>();

        _logger.LogDebug("Invoking dispatcher for morph animation...");
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                var easing = CreateEasingFunction();
                var duration = TimeSpan.FromMilliseconds(_parameters.DurationMs);
                _logger.LogDebug("Starting morph animation with duration: {Duration}", duration);

                var widthAnimation = new DoubleAnimation
                {
                    To = targetWidth,
                    Duration = duration,
                    EasingFunction = easing
                };

                var heightAnimation = new DoubleAnimation
                {
                    To = targetHeight,
                    Duration = duration,
                    EasingFunction = easing
                };

                var completed = false;
                widthAnimation.Completed += (s, e) =>
                {
                    _logger.LogDebug("Width animation completed");
                    if (!completed)
                    {
                        completed = true;
                        tcs.TrySetResult(true);
                    }
                };

                _window.BeginAnimation(FrameworkElement.WidthProperty, widthAnimation);
                _window.BeginAnimation(FrameworkElement.HeightProperty, heightAnimation);

                if (_window is IslandOverlayWindow islandWindow)
                {
                    AnimateCornerRadius(islandWindow, targetCornerRadius, duration, easing);
                }

                _logger.LogDebug("Animations started on window");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Morph animation failed");
                tcs.TrySetException(ex);
            }
        });

        _logger.LogDebug("Dispatcher invoke completed, waiting for morph animation to complete...");
        await tcs.Task;
        _logger.LogDebug("Morph animation completed");
    }

    private void AnimateCornerRadius(IslandOverlayWindow window, double targetRadius, TimeSpan duration, IEasingFunction easing)
    {
        var border = window.BackgroundBorder;
        if (border == null) return;

        // UNSICHER: WPF can't animate CornerRadius struct directly with DoubleAnimation.
        // For now, set corner radius immediately. When Composition API is available,
        // implement proper spring animation on rounded rect geometry.
        border.CornerRadius = new CornerRadius(targetRadius);
    }

    private IEasingFunction CreateEasingFunction()
    {
        // Approximate spring easing with QuadraticEase
        // TODO: Implement proper spring easing when Composition API is ready
        return new QuadraticEase { EasingMode = EasingMode.EaseOut };
    }

    public async Task FadeInAsync(double durationMs = 200)
    {
        if (!IsInitialized || _window == null) return;

        _logger.LogDebug("FadeInAsync: duration={Duration}ms", durationMs);

        var tcs = new TaskCompletionSource<bool>();

        _logger.LogDebug("Invoking dispatcher for FadeIn animation...");
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                var animation = new DoubleAnimation
                {
                    From = 0,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(durationMs),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };

                animation.Completed += (s, e) =>
                {
                    _logger.LogDebug("FadeIn animation completed");
                    tcs.TrySetResult(true);
                };
                _window.BeginAnimation(UIElement.OpacityProperty, animation);
                _logger.LogDebug("FadeIn animation started on window");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FadeIn animation failed");
                tcs.TrySetException(ex);
            }
        });

        _logger.LogDebug("Dispatcher invoke completed, waiting for FadeIn animation to complete...");
        await tcs.Task;
        _logger.LogDebug("FadeIn animation completed");
    }

    public async Task FadeOutAsync(double durationMs = 200)
    {
        if (!IsInitialized || _window == null) return;

        var tcs = new TaskCompletionSource<bool>();

        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                var animation = new DoubleAnimation
                {
                    From = 1,
                    To = 0,
                    Duration = TimeSpan.FromMilliseconds(durationMs),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                };

                animation.Completed += (s, e) => tcs.TrySetResult(true);
                _window.BeginAnimation(UIElement.OpacityProperty, animation);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FadeOut animation failed");
                tcs.TrySetException(ex);
            }
        });

        await tcs.Task;
    }

    public Task SetPositionAsync(double x, double y)
    {
        if (!IsInitialized || _window == null) return Task.CompletedTask;

        _window.Left = x;
        _window.Top = y;
        return Task.CompletedTask;
    }

    public Task SetSizeAsync(double width, double height)
    {
        if (!IsInitialized || _window == null) return Task.CompletedTask;

        _window.Width = width;
        _window.Height = height;
        return Task.CompletedTask;
    }

    public void UpdateAnimationParameters(AnimationParameters parameters)
    {
        _parameters = parameters;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _window = null;
    }
}