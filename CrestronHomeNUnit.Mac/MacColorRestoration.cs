// Copyright (c) 2026 Neil Colvin. MIT licensed.
namespace CrestronHomeNUnit.Mac;

/// <summary>Independently observed physical and native Home feedback for the same colour-capable light.
/// Values are normalized to zero through one. Colour mode means active hue/saturation (HSV).</summary>
public sealed record MacColorFeedback(
    bool DeviceOn, bool DeviceColorMode, double DeviceBrightness, double DeviceSaturation, double DeviceHue,
    bool HomeOn, bool HomeColorMode, double HomeBrightness, double HomeSaturation)
{
    internal void Validate()
    {
        if (!Valid(DeviceBrightness) || !Valid(DeviceSaturation) ||
            !Valid(HomeBrightness) || !Valid(HomeSaturation) || !Valid(DeviceHue))
            throw new InvalidOperationException("Colour feedback must contain finite normalized levels.");
    }

    private static bool Valid(double value) => double.IsFinite(value) && value is >= 0 and <= 1;
}

/// <summary>
/// Optional recovery for a reviewed HSV light whose UI cannot set zero saturation exactly, or whose
/// Home feedback needs a normal brightness command to refresh after an external change.
/// Callbacks must address the same independently verified device and obey its reservation.
/// </summary>
/// <param name="ReadFeedback">Reads the physical device and native Home state independently of the UI.</param>
/// <param name="SetDeviceZeroSaturation">Sets exact physical saturation zero while preserving current hue, brightness, power and HSV mode.</param>
/// <param name="SetHomeBrightnessAndVerifyUi">Sets a distinct positive brightness through ordinary Home control and verifies the UI.</param>
/// <param name="RefreshBrightness">Reviewed, device-supported normalized brightness to use for feedback refresh.</param>
/// <param name="BrightnessTolerance">Tolerance for brightness only, accounting for the device and Home quantization.</param>
/// <param name="FeedbackTimeout">Maximum observation time per step. Saturation itself is verified exactly.</param>
public sealed record MacZeroSaturationRecovery(
    Func<CancellationToken, Task<MacColorFeedback>> ReadFeedback,
    Func<CancellationToken, Task> SetDeviceZeroSaturation,
    Func<double, CancellationToken, Task> SetHomeBrightnessAndVerifyUi,
    double RefreshBrightness, double BrightnessTolerance, TimeSpan FeedbackTimeout)
{
    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(ReadFeedback);
        ArgumentNullException.ThrowIfNull(SetDeviceZeroSaturation);
        ArgumentNullException.ThrowIfNull(SetHomeBrightnessAndVerifyUi);
        if (!double.IsFinite(RefreshBrightness) || RefreshBrightness is <= 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(RefreshBrightness));
        if (!double.IsFinite(BrightnessTolerance) || BrightnessTolerance is < 0 or >= 1)
            throw new ArgumentOutOfRangeException(nameof(BrightnessTolerance));
        if (FeedbackTimeout <= TimeSpan.Zero || FeedbackTimeout > TimeSpan.FromMinutes(2))
            throw new ArgumentOutOfRangeException(nameof(FeedbackTimeout));
    }
}
