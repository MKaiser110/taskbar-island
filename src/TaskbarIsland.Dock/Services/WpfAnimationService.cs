using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

using Microsoft.Extensions.Logging;

namespace TaskbarIsland.Dock.Services;

public sealed record SpringConfig
{
    public double Stiffness { get; init; } = 180;
    public double Damping { get; init; } = 20;
    public double Mass { get; init; } = 1;
}

public sealed class WpfAnimationService : IDisposable
{
    private readonly ILogger<WpfAnimationService> _logger;
    private bool _disposed;

    public WpfAnimationService(ILogger<WpfAnimationService> logger)
    {
        _logger = logger;
    }

    public void AnimateScale(FrameworkElement element, double targetScale, SpringConfig spring, Action? onCompleted = null)
    {
        if (_disposed) return;

        try
        {
            var animation = new DoubleAnimation
            {
                To = targetScale,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            if (onCompleted != null)
            {
                animation.Completed += (_, _) => onCompleted();
            }

            element.RenderTransformOrigin = new Point(0.5, 0.5);
            if (element.RenderTransform is not ScaleTransform)
            {
                element.RenderTransform = new ScaleTransform(1, 1);
            }

            if (element.RenderTransform is ScaleTransform scaleTransform)
            {
                scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
                scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start scale animation");
        }
    }

    public void AnimateOffset(FrameworkElement element, double targetX, double targetY, SpringConfig spring, Action? onCompleted = null)
    {
        if (_disposed) return;

        try
        {
            var animationX = new DoubleAnimation
            {
                To = targetX,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            var animationY = new DoubleAnimation
            {
                To = targetY,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            if (onCompleted != null)
            {
                animationX.Completed += (_, _) => onCompleted();
            }

            if (element.RenderTransform is not TranslateTransform)
            {
                element.RenderTransform = new TranslateTransform(0, 0);
            }

            if (element.RenderTransform is TranslateTransform translateTransform)
            {
                translateTransform.BeginAnimation(TranslateTransform.XProperty, animationX);
                translateTransform.BeginAnimation(TranslateTransform.YProperty, animationY);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start offset animation");
        }
    }

    public void AnimateSize(FrameworkElement element, double targetWidth, double targetHeight, SpringConfig spring, Action? onCompleted = null)
    {
        if (_disposed) return;

        try
        {
            var animationWidth = new DoubleAnimation
            {
                To = targetWidth,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            var animationHeight = new DoubleAnimation
            {
                To = targetHeight,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            if (onCompleted != null)
            {
                animationWidth.Completed += (_, _) => onCompleted();
            }

            element.BeginAnimation(FrameworkElement.WidthProperty, animationWidth);
            element.BeginAnimation(FrameworkElement.HeightProperty, animationHeight);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start size animation");
        }
    }

    public void StopAnimation(FrameworkElement element, string propertyName)
    {
        if (_disposed) return;

        try
        {
            var dp = DependencyPropertyDescriptor.FromName(propertyName, typeof(FrameworkElement), typeof(FrameworkElement));
            dp?.SetValue(element, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to stop animation for {Property}", propertyName);
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }
}