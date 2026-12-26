// Copyright (c) 2026 Neil Colvin. MIT licensed.
namespace CrestronHomeNUnit.Mac;

/// <summary>The direction of increasing values along an observed slider track.</summary>
public enum MacSliderDirection
{
    LeftToRight,
    RightToLeft,
    TopToBottom,
    BottomToTop
}

/// <summary>
/// A fixture-defined slider whose track and direction have been verified against the app.
/// Minimum and maximum track positions are fractions of the control's width or height,
/// measured in the direction of increasing values. Both must be inside the control.
/// </summary>
public sealed record MacSliderTrack(MacSelector Selector, MacSliderDirection Direction,
    double MinimumPosition, double MaximumPosition)
{
    internal void Validate(double fraction)
    {
        ArgumentNullException.ThrowIfNull(Selector);
        if (!Enum.IsDefined(Direction)) throw new ArgumentOutOfRangeException(nameof(Direction));
        if (!double.IsFinite(fraction) || fraction is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(fraction));
        if (!double.IsFinite(MinimumPosition) || !double.IsFinite(MaximumPosition) ||
            MinimumPosition <= 0 || MaximumPosition >= 1 || MinimumPosition >= MaximumPosition)
            throw new ArgumentException("Slider track positions must be ordered fractions strictly inside the control.");
    }

    internal (double X, double Y) Point(MacBounds bounds, double fraction)
    {
        Validate(fraction);
        double position = MinimumPosition + (MaximumPosition - MinimumPosition) * fraction;
        return Direction switch
        {
            MacSliderDirection.LeftToRight => (bounds.X + bounds.Width * position, bounds.Y + bounds.Height / 2),
            MacSliderDirection.RightToLeft => (bounds.X + bounds.Width * (1 - position), bounds.Y + bounds.Height / 2),
            MacSliderDirection.TopToBottom => (bounds.X + bounds.Width / 2, bounds.Y + bounds.Height * position),
            MacSliderDirection.BottomToTop => (bounds.X + bounds.Width / 2, bounds.Y + bounds.Height * (1 - position)),
            _ => throw new ArgumentOutOfRangeException(nameof(Direction))
        };
    }
}
