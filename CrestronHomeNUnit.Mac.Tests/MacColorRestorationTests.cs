// Copyright (c) 2026 Neil Colvin. MIT licensed.
using System.Text.Json;
using NUnit.Framework;

namespace CrestronHomeNUnit.Mac.Tests;

public sealed class MacColorRestorationTests
{
    private string root = null!;
    private static readonly MacTestIdentity Identity = new("192.0.2.1", "fixture", new string('a', 64), "4.12.11", "27.3.1");
    private static readonly MacColorFeedback Color = new(true, true, 1, .01, .25, true, true, 1, .01);
    private static readonly FullState Original = new(false, 0, 1, 4094, 0, 0, false, 0, 0, 4094, 0);
    private sealed record FullState(bool On, double Brightness, double RememberedBrightness, int Temperature,
        int Hue, int Saturation, bool ColorMode, double HomeBrightness, int HomeSaturation, int BaselineTemperature, int BaselineSaturation);

    [SetUp] public void Setup() => root = Path.Combine(TestContext.CurrentContext.WorkDirectory, "mac-color-" + Guid.NewGuid().ToString("N"));
    [TearDown] public void Cleanup() { if (Directory.Exists(root)) Directory.Delete(root, true); }

    private Task<MacTestSession> Open(MacTests.Fake fake, Func<CancellationToken, Task>? ownership = null) =>
        MacTestSession.OpenAsync(fake, root, Identity, ownership ?? (_ => Task.CompletedTask));

    private sealed class Fixture
    {
        public MacColorFeedback Feedback = Color;
        public FullState Full = Original with { On = true, Brightness = .5, HomeSaturation = 1 };
        public List<string> Calls { get; } = [];
        public Action? DuringZero;
        public Action? DuringRefresh;
        public Action? DuringRestore;
        public MacZeroSaturationRecovery Recovery => new(_ => Task.FromResult(Feedback), ct =>
        {
            ct.ThrowIfCancellationRequested();
            Calls.Add("zero");
            Feedback = Feedback with { DeviceSaturation = 0 };
            DuringZero?.Invoke();
            return Task.CompletedTask;
        }, (target, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            Calls.Add("refresh");
            Feedback = Feedback with { DeviceBrightness = target, HomeBrightness = target, HomeSaturation = 0 };
            DuringRefresh?.Invoke();
            return Task.CompletedTask;
        }, .5, .001, TimeSpan.FromMilliseconds(500));
        public Task<FullState> Read(CancellationToken _) => Task.FromResult(Full);
        public Task Restore(FullState state, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Calls.Add("restore");
            Full = state;
            DuringRestore?.Invoke();
            return Task.CompletedTask;
        }
    }

    [Test] public async Task ZeroThenHomeBrightnessThenExactFullRestore()
    {
        var f = new Fixture();
        var transport = new MacTests.Fake();
        await using var session = await Open(transport);
        await session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery);
        Assert.That(f.Calls, Is.EqualTo(new[] { "zero", "refresh", "restore" }));
        Assert.That(f.Full, Is.EqualTo(Original));
        Assert.That(f.Feedback.DeviceSaturation, Is.Zero);
        Assert.That(f.Feedback.HomeSaturation, Is.Zero);
        Assert.That(transport.Requests.Any(p => p.EndsWith("/source")), Is.True);
        using var report = JsonDocument.Parse(File.ReadAllText(Directory.GetFiles(root, "*-color-restore-result.json").Single()));
        Assert.That(report.RootElement.GetProperty("Passed").GetBoolean(), Is.True);
        Assert.That(report.RootElement.GetProperty("Restored").GetBoolean(), Is.True);
    }

    [Test] public async Task AlreadyZeroSkipsBothRecoveryCommands()
    {
        var f = new Fixture { Feedback = Color with { DeviceSaturation = 0, HomeSaturation = 0 } };
        await using var session = await Open(new MacTests.Fake());
        await session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery);
        Assert.That(f.Calls, Is.EqualTo(new[] { "restore" }));
    }

    [Test] public async Task AlreadyPhysicalZeroOnlyRefreshesHome()
    {
        var f = new Fixture { Feedback = Color with { DeviceSaturation = 0 } };
        await using var session = await Open(new MacTests.Fake());
        await session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery);
        Assert.That(f.Calls, Is.EqualTo(new[] { "refresh", "restore" }));
    }

    [Test] public async Task DriverThatAlreadyPublishesZeroDoesNotNeedBrightnessChange()
    {
        var f = new Fixture();
        f.DuringZero = () => f.Feedback = f.Feedback with { HomeSaturation = 0 };
        await using var session = await Open(new MacTests.Fake());
        await session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery);
        Assert.That(f.Calls, Is.EqualTo(new[] { "zero", "restore" }));
    }

    [Test] public async Task OtherColourModelsCanUseExactRestorationWithoutHsvRecovery()
    {
        var f = new Fixture();
        await using var session = await Open(new MacTests.Fake());
        await session.RestoreColorStateAsync(Original, f.Read, f.Restore);
        Assert.That(f.Calls, Is.EqualTo(new[] { "restore" }));
    }

    [TestCase("device-off")][TestCase("home-off")][TestCase("white")][TestCase("home-white")]
    [TestCase("brightness-disagreement")][TestCase("bad-value")]
    public async Task UnsafeStartingStatePreventsRecoveryButRestoresOriginal(string state)
    {
        var f = new Fixture { Feedback = state switch
        {
            "device-off" => Color with { DeviceOn = false },
            "home-off" => Color with { HomeOn = false },
            "white" => Color with { DeviceColorMode = false },
            "home-white" => Color with { HomeColorMode = false },
            "brightness-disagreement" => Color with { HomeBrightness = .1 },
            _ => Color with { HomeSaturation = double.NaN }
        } };
        await using var session = await Open(new MacTests.Fake());
        await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(f.Calls, Is.EqualTo(new[] { "restore" }));
        Assert.That(f.Full, Is.EqualTo(Original));
    }

    [TestCase(0)][TestCase(1)][TestCase(double.NaN)]
    public async Task RefreshMustBeDistinctPositiveFinite(double target)
    {
        var f = new Fixture();
        await using var session = await Open(new MacTests.Fake());
        await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery with { RefreshBrightness = target }));
        Assert.That(f.Calls, Does.Not.Contain("refresh"));
        Assert.That(f.Calls.Last(), Is.EqualTo("restore"));
    }

    [Test] public async Task ZeroMustRemainInHsvAndPreserveBrightness()
    {
        var f = new Fixture();
        f.DuringZero = () => f.Feedback = f.Feedback with { DeviceBrightness = .4, DeviceColorMode = false };
        await using var session = await Open(new MacTests.Fake());
        await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(f.Calls, Is.EqualTo(new[] { "zero", "restore" }));
    }

    [Test] public async Task PhysicalHueMustBeUnchangedByZeroAndRefresh()
    {
        var f = new Fixture();
        f.DuringRefresh = () => f.Feedback = f.Feedback with { DeviceHue = .1 };
        await using var session = await Open(new MacTests.Fake());
        await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(f.Calls, Is.EqualTo(new[] { "zero", "refresh", "restore" }));
    }

    [Test] public async Task PhysicalZeroIsExactAndNeverRoundedByBrightnessTolerance()
    {
        var f = new Fixture();
        f.DuringZero = () => f.Feedback = f.Feedback with { DeviceSaturation = .0001 };
        await using var session = await Open(new MacTests.Fake());
        await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(f.Calls, Is.EqualTo(new[] { "zero", "restore" }));
    }

    [Test] public async Task NativeZeroIsExactAndFailureDoesNotReplayInput()
    {
        var f = new Fixture();
        f.DuringRefresh = () => f.Feedback = f.Feedback with { HomeSaturation = .0001 };
        await using var session = await Open(new MacTests.Fake());
        await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(f.Calls, Is.EqualTo(new[] { "zero", "refresh", "restore" }));
    }

    [Test] public async Task CancellationOrFailedRefreshStillRestores()
    {
        var f = new Fixture();
        using var cancel = new CancellationTokenSource();
        f.DuringRefresh = () => { cancel.Cancel(); throw new IOException("refresh failed"); };
        await using var session = await Open(new MacTests.Fake());
        var error = await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery, cancel.Token));
        Assert.That(error!.InnerExceptions.Single().Message, Is.EqualTo("refresh failed"));
        Assert.That(f.Calls, Is.EqualTo(new[] { "zero", "refresh", "restore" }));
        Assert.That(f.Full, Is.EqualTo(Original));
    }

    [Test] public async Task InexactOriginalStateFailsEvenIfZeroRecoverySucceeded()
    {
        var f = new Fixture();
        f.DuringRestore = () => f.Full = f.Full with { BaselineSaturation = 1 };
        await using var session = await Open(new MacTests.Fake());
        var result = await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(result!.InnerExceptions.Single().Message, Does.Contain("restoration was not confirmed"));
    }

    [Test] public async Task BothRecoveryAndRestorationErrorsAreRetained()
    {
        var f = new Fixture();
        f.DuringZero = () => throw new IOException("zero");
        f.DuringRestore = () => throw new IOException("restore");
        await using var session = await Open(new MacTests.Fake());
        var result = await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(result!.InnerExceptions.Select(e => e.Message), Is.EqualTo(new[] { "zero", "restore" }));
    }

    [Test] public async Task LostOwnershipPreventsBothRecoveryAndDeviceRestoration()
    {
        var f = new Fixture();
        bool owned = true;
        await using var session = await Open(new MacTests.Fake(), _ => owned ? Task.CompletedTask : Task.FromException(new IOException("lost")));
        owned = false;
        await Assert.ThrowsAsync<AggregateException>(() => session.RestoreColorStateAsync(Original, f.Read, f.Restore, f.Recovery));
        Assert.That(f.Calls, Is.Empty);
    }
}
