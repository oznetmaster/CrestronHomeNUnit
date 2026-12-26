// Copyright (c) 2026 Neil Colvin. MIT licensed.
using System.Text.Json;
using NUnit.Framework;

namespace CrestronHomeNUnit.Mac.Tests;

public sealed class MacSliderTests
{
    private string root = null!;
    private static readonly MacTestIdentity Identity = new("192.0.2.1", "fixture", new string('a', 64), "4.12.11", "27.3.1");
    private static readonly MacSelector Row = new("XCUIElementTypeOther", "row");
    private static readonly MacSelector Marker = new("XCUIElementTypeStaticText", "title", "Demo");
    private static readonly MacSelector Slider = new MacSelector("XCUIElementTypeSlider", "", "") { Scope = new(Row, Marker) };
    private static readonly MacSliderTrack Track = new(Slider, MacSliderDirection.LeftToRight, 0.1, 0.9);

    [SetUp] public void Setup() => root = Path.Combine(TestContext.CurrentContext.WorkDirectory, "mac-slider-" + Guid.NewGuid().ToString("N"));
    [TearDown] public void Cleanup() { if (Directory.Exists(root)) Directory.Delete(root, true); }

    private static string MakeRow(string label, int x = 20, int y = 40, int width = 200, int height = 50, string extra = "") =>
        $"""<XCUIElementTypeOther identifier="row"><XCUIElementTypeStaticText identifier="title" label="{label}"/><XCUIElementTypeSlider identifier="" label="" enabled="true" x="{x}" y="{y}" width="{width}" height="{height}" {extra}/></XCUIElementTypeOther>""";

    private static string Fixture(string? rows = null) => MacTests.Window(rows ?? MakeRow("Demo") + MakeRow("Other", 400));
    private Task<MacTestSession> Open(MacTests.Fake fake) => MacTestSession.OpenAsync(fake, root, Identity, _ => Task.CompletedTask);

    [TestCase(MacSliderDirection.LeftToRight, 0, 40, 65)]
    [TestCase(MacSliderDirection.LeftToRight, .25, 80, 65)]
    [TestCase(MacSliderDirection.RightToLeft, .25, 160, 65)]
    [TestCase(MacSliderDirection.TopToBottom, .25, 120, 55)]
    [TestCase(MacSliderDirection.BottomToTop, .25, 120, 75)]
    [TestCase(MacSliderDirection.LeftToRight, 1, 200, 65)]
    public async Task CalibratedDirectionAndEndpointsUseOneClick(MacSliderDirection direction, double fraction, double x, double y)
    {
        var fake = new MacTests.Fake { Source = () => Fixture() };
        await using var session = await Open(fake);
        await session.SetSliderPositionAsync(Track with { Direction = direction }, fraction);
        using var intent = JsonDocument.Parse(File.ReadAllText(Directory.GetFiles(root, "*-input-intent.json").Single()));
        Assert.That(intent.RootElement.GetProperty("X").GetDouble(), Is.EqualTo(x).Within(1e-8));
        Assert.That(intent.RootElement.GetProperty("Y").GetDouble(), Is.EqualTo(y).Within(1e-8));
        Assert.That(intent.RootElement.GetProperty("RequestedFraction").GetDouble(), Is.EqualTo(fraction));
        Assert.That(fake.Clicks, Is.EqualTo(1));
    }

    [Test] public async Task MarkerDepthDistinguishesNestedAnonymousAncestors()
    {
        const string other = "XCUIElementTypeOther";
        var anonymous = new MacSelector(other, "", "");
        var nested = "<XCUIElementTypeOther identifier='' label=''><XCUIElementTypeOther identifier='' label=''>" +
            "<XCUIElementTypeOther identifier='header'><XCUIElementTypeStaticText identifier='title' label='Demo'/></XCUIElementTypeOther>" +
            "<XCUIElementTypeSlider identifier='' label='' enabled='true' x='20' y='40' width='200' height='50'/>" +
            "</XCUIElementTypeOther></XCUIElementTypeOther>";
        var fake = new MacTests.Fake { Source = () => Fixture(nested) };
        await using var session = await Open(fake);
        var broad = Slider with { Scope = new(anonymous, Marker) };
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.SetSliderPositionAsync(Track with { Selector = broad }, .5));
        await session.SetSliderPositionAsync(Track with { Selector = broad with { Scope = new(anonymous, Marker, 2) } }, .5);
        Assert.That(fake.Clicks, Is.EqualTo(1));
    }

    [Test] public async Task CoordinatesUseFreshHierarchy()
    {
        int reads = 0;
        var fake = new MacTests.Fake { Source = () => Fixture(MakeRow("Demo", ++reads == 1 ? 20 : 220)) };
        await using var session = await Open(fake);
        await session.SetSliderPositionAsync(Track, .5);
        Assert.That(fake.ClickPayloads.Single(), Is.EqualTo("""{"script":"macos: click","args":[{"x":320,"y":65}]}"""));
    }

    [TestCase(double.NaN)][TestCase(double.PositiveInfinity)][TestCase(-.1)][TestCase(1.1)]
    public async Task InvalidFractionsPreventInput(double fraction)
    {
        var fake = new MacTests.Fake { Source = () => Fixture() };
        await using var session = await Open(fake);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.SetSliderPositionAsync(Track, fraction));
        Assert.That(fake.Clicks, Is.Zero);
    }

    [TestCase(0, .9)][TestCase(.1, 1)][TestCase(.9, .1)][TestCase(double.NaN, .9)]
    public async Task InvalidCalibrationPreventsInput(double min, double max)
    {
        var fake = new MacTests.Fake { Source = () => Fixture() };
        await using var session = await Open(fake);
        Assert.Throws<ArgumentException>(() => session.SetSliderPositionAsync(Track with { MinimumPosition = min, MaximumPosition = max }, .5));
        Assert.That(fake.Clicks, Is.Zero);
    }

    [TestCase("duplicate")][TestCase("missing")][TestCase("offscreen")][TestCase("hidden")]
    public async Task UnsafeFreshSliderPreventsInput(string scenario)
    {
        int reads = 0;
        var bad = scenario switch
        {
            "duplicate" => MakeRow("Demo") + MakeRow("Demo"),
            "missing" => MakeRow("Other"),
            "offscreen" => MakeRow("Demo", 1000),
            _ => MakeRow("Demo", extra: "visible=\"false\"")
        };
        var fake = new MacTests.Fake { Source = () => Fixture(++reads == 1 ? null : bad) };
        await using var session = await Open(fake);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.SetSliderPositionAsync(Track, .5));
        Assert.That(fake.Clicks, Is.Zero);
    }

    [Test] public async Task FailedSliderInputIsNotReplayed()
    {
        var fake = new MacTests.Fake { Source = () => Fixture(), FailClick = true };
        await using var session = await Open(fake);
        await Assert.ThrowsAsync<IOException>(() => session.SetSliderPositionAsync(Track, .5));
        Assert.That(fake.Clicks, Is.EqualTo(1));
        Assert.That(Directory.GetFiles(root, "*-input-returned.json"), Is.Empty);
    }

    [Test] public async Task SliderNeedsForegroundAndOwnership()
    {
        bool owned = true;
        var fake = new MacTests.Fake { Source = () => Fixture(), AppState = 3 };
        await using var session = await MacTestSession.OpenAsync(fake, root, Identity,
            _ => owned ? Task.CompletedTask : Task.FromException(new IOException("ownership lost")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.SetSliderPositionAsync(Track, .5));
        fake.AppState = 4;
        owned = false;
        await Assert.ThrowsAsync<IOException>(() => session.SetSliderPositionAsync(Track, .5));
        Assert.That(fake.Clicks, Is.Zero);
    }

    [Test] public async Task SliderIntentIncludesHashAndIsRecordedBeforeInput()
    {
        var fake = new MacTests.Fake { Source = () => Fixture() };
        await using var session = await Open(fake);
        fake.BeforeClick = () =>
        {
            using var intent = JsonDocument.Parse(File.ReadAllText(Directory.GetFiles(root, "*-input-intent.json").Single()));
            var xml = File.ReadAllBytes(Path.Combine(root, intent.RootElement.GetProperty("SourceFile").GetString()!));
            Assert.That(intent.RootElement.GetProperty("SourceSha256").GetString(),
                Is.EqualTo(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(xml))));
        };
        await session.SetSliderPositionAsync(Track, .5);
        Assert.That(Directory.GetFiles(root, "*-input-returned.json"), Has.Length.EqualTo(1));
    }

    private sealed record LightState(bool On, double Level, double Remembered);

    [Test] public async Task LevelTestRestoresCompleteState()
    {
        var initial = new LightState(false, 0, 1);
        var state = initial;
        bool home = false;
        await using var session = await Open(new MacTests.Fake { Source = () => Fixture() });
        await session.VerifyLevelControlAsync(.5, .001, _ => Task.FromResult(state), s => s.Level,
            (_, _) => { state = new(true, 32767d / 65535, .5); return Task.CompletedTask; },
            (target, _) => { state = target; return Task.CompletedTask; },
            _ => { home = true; return Task.CompletedTask; });
        Assert.That(state, Is.EqualTo(initial));
        Assert.That(home, Is.True);
    }

    [Test] public async Task FailedLevelTestStillRestoresAndRejectsPartialRestoration()
    {
        var state = new LightState(false, 0, 1);
        bool home = false;
        await using var session = await Open(new MacTests.Fake { Source = () => Fixture() });
        var error = await Assert.ThrowsAsync<AggregateException>(() => session.VerifyLevelControlAsync(.5, .001,
            _ => Task.FromResult(state), s => s.Level,
            (_, _) => { state = new(true, .4, .4); return Task.CompletedTask; },
            (_, _) => { state = new(false, 0, .4); return Task.CompletedTask; },
            _ => { home = true; return Task.CompletedTask; }));
        Assert.That(error!.InnerExceptions, Has.Count.EqualTo(2));
        Assert.That(home, Is.True);
    }
    [Test] public async Task LevelCancellationGetsAnIndependentRestorationBudget()
    {
        var initial = new LightState(true, .25, .25);
        var state = initial;
        bool home = false;
        using var cancel = new CancellationTokenSource();
        await using var session = await Open(new MacTests.Fake { Source = () => Fixture() });
        await Assert.ThrowsAsync<AggregateException>(() => session.VerifyLevelControlAsync(.5, .01,
            _ => Task.FromResult(state), s => s.Level,
            (_, token) => { state = new(true, .5, .5); cancel.Cancel(); token.ThrowIfCancellationRequested(); return Task.CompletedTask; },
            (target, token) => { Assert.That(token.IsCancellationRequested, Is.False); state = target; return Task.CompletedTask; },
            _ => { home = true; return Task.CompletedTask; }, cancel.Token));
        Assert.That(state, Is.EqualTo(initial));
        Assert.That(home, Is.True);
    }
}
