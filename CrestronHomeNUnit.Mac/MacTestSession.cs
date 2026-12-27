// Copyright (c) 2026 Neil Colvin. MIT licensed.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CrestronHomeNUnit.Mac;

/// <summary>Identity supplied by the fixture after independently checking the processor and selected candidate.
/// Driver acceptance tests identify the installed driver and its candidate archive. Infrastructure-only
/// navigation identifies that scope explicitly and hashes the actual Mac library under test.
/// Metadata is attribution, not proof of an active app connection.</summary>
public sealed record MacTestIdentity(string ProcessorAddress, string DriverIdentity, string CandidateSha256,
    string AppVersion, string MacOsVersion);

/// <summary>One explicitly owned Appium session. Use serially; retain evidence in a new private directory.
/// The job owns the Mac/processor reservations, tunnel and Appium/XCTest service lifetime.</summary>
public sealed class MacTestSession : IAsyncDisposable
{
    private readonly IMacTransport transport;
    private readonly string root;
    private readonly Func<CancellationToken, Task> verifyOwnership;
    private string? sessionId;
    private int sequence;
    private bool disposed;
    public string EvidenceDirectory => root;
    public const string BundleId = "com.crestron.home";
    private const int RunningForegroundAppState = 4; // XCUIApplication.State.runningForeground.

    private MacTestSession(IMacTransport transport, string root, Func<CancellationToken, Task> verifyOwnership)
    { this.transport = transport; this.root = root; this.verifyOwnership = verifyOwnership; }

    public static async Task<MacTestSession> OpenAsync(IMacTransport transport, string evidenceDirectory,
        MacTestIdentity identity, Func<CancellationToken, Task> verifyOwnership, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(verifyOwnership);
        ArgumentNullException.ThrowIfNull(identity);
        if (string.IsNullOrWhiteSpace(identity.ProcessorAddress) || string.IsNullOrWhiteSpace(identity.DriverIdentity) ||
            string.IsNullOrWhiteSpace(identity.AppVersion) || string.IsNullOrWhiteSpace(identity.MacOsVersion) ||
            identity.CandidateSha256.Length != 64 || !identity.CandidateSha256.All(char.IsAsciiHexDigit))
            throw new ArgumentException("Provide verified processor, driver, candidate, app and OS identities.", nameof(identity));
        if (!Path.IsPathFullyQualified(evidenceDirectory) || Directory.Exists(evidenceDirectory) || File.Exists(evidenceDirectory))
            throw new ArgumentException("Provide a new absolute private evidence directory.", nameof(evidenceDirectory));
        await verifyOwnership(cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(evidenceDirectory);
        var session = new MacTestSession(transport, evidenceDirectory, verifyOwnership);
        await session.RecordAsync("identity", new { Identity = identity, BundleId, StartedUtc = DateTimeOffset.UtcNow }, cancellationToken).ConfigureAwait(false);
        try
        {
            var created = await transport.SendAsync(HttpMethod.Post, "session", new
            {
                capabilities = new { alwaysMatch = new Dictionary<string, object>
                {
                    ["platformName"] = "mac", ["appium:automationName"] = "mac2", ["appium:bundleId"] = BundleId,
                    ["appium:noReset"] = true, ["appium:skipAppKill"] = true,
                    ["appium:systemHost"] = "127.0.0.1", ["appium:serverStartupTimeout"] = 60000
                } }
            }, cancellationToken).ConfigureAwait(false);
            session.sessionId = created.GetProperty("sessionId").GetString();
            if (string.IsNullOrWhiteSpace(session.sessionId)) throw new InvalidDataException("Mac2 returned no session identity.");
            await session.RecordAsync("session", new { session.sessionId }, cancellationToken).ConfigureAwait(false);
            await session.CommandAsync(HttpMethod.Post, "execute/sync", new { script = "macos: activateApp", args = new[] { new { bundleId = BundleId } } }, cancellationToken).ConfigureAwait(false);
            return session;
        }
        catch (Exception original)
        {
            try { await session.DisposeAsync().ConfigureAwait(false); }
            catch (Exception cleanup) { throw new AggregateException("Mac session opening and cleanup failed.", original, cleanup); }
            throw;
        }
    }

    private async Task<JsonElement> CommandAsync(HttpMethod method, string suffix, object? body, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await verifyOwnership(token).ConfigureAwait(false);
        return await transport.SendAsync(method, "session/" + Uri.EscapeDataString(sessionId!) + "/" + suffix, body, token).ConfigureAwait(false);
    }

    public async Task<MacHierarchy> ReadAsync(CancellationToken token = default)
    {
        var value = await CommandAsync(HttpMethod.Get, "source", null, token).ConfigureAwait(false);
        return new MacHierarchy(value.GetString() ?? throw new InvalidDataException("No Mac hierarchy returned."));
    }

    /// <summary>Retains the exact hierarchy, screenshot and SHA-256 inventory. Evidence may contain private Home data.</summary>
    public async Task<MacHierarchy> CaptureAsync(string label, CancellationToken token = default)
    {
        var hierarchy = await ReadAsync(token).ConfigureAwait(false);
        var observed = DateTimeOffset.UtcNow;
        var image = await CommandAsync(HttpMethod.Get, "screenshot", null, token).ConfigureAwait(false);
        var png = Convert.FromBase64String(image.GetString() ?? "");
        if (png.Length < 8 || !png.AsSpan(0, 8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}))
            throw new InvalidDataException("Mac2 screenshot is not PNG.");
        var prefix = Next(label);
        var xml = Encoding.UTF8.GetBytes(hierarchy.Xml);
        await WriteNewAsync(prefix + ".xml", xml, token).ConfigureAwait(false);
        await WriteNewAsync(prefix + ".png", png, token).ConfigureAwait(false);
        await WriteNewAsync(prefix + ".json", JsonSerializer.SerializeToUtf8Bytes(new
        {
            HierarchyObservedUtc = observed, CapturedUtc = DateTimeOffset.UtcNow,
            XmlSha256 = Convert.ToHexStringLower(SHA256.HashData(xml)), PngSha256 = Convert.ToHexStringLower(SHA256.HashData(png))
        }), token).ConfigureAwait(false);
        return hierarchy;
    }

    /// <summary>Retains fresh evidence and intent, requires a unique visible control with valid bounds,
    /// then sends exactly one global-coordinate click to its center.
    /// An ambiguous/failed click is not replayed. Use only for explicitly reviewed navigation or device controls.</summary>
    public Task ClickAsync(MacSelector selector, CancellationToken token = default) =>
        ClickAsync(selector, hierarchy => hierarchy.RequireClickTarget(selector), null, null, token);

    /// <summary>Clicks one calibrated slider track position using fresh bounds and foreground verification.
    /// The fraction is relative to the fixture-defined track, from zero to one.
    /// A returned click does not establish the resulting value; verify UI and independent feedback.</summary>
    public Task SetSliderPositionAsync(MacSliderTrack track, double fraction, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(track);
        track.Validate(fraction);
        return ClickAsync(track.Selector, hierarchy => hierarchy.RequireSliderTarget(track, fraction), track, fraction, token);
    }

    private async Task ClickAsync(MacSelector selector, Func<MacHierarchy, MacClickTarget> resolve,
        MacSliderTrack? track, double? fraction, CancellationToken token)
    {
        resolve(await CaptureAsync("before-click", token).ConfigureAwait(false));
        // Global coordinates must not be dispatched to an app which has lost the foreground.
        var appState = await CommandAsync(HttpMethod.Post, "execute/sync",
            new { script = "macos: queryAppState", args = new[] { new { bundleId = BundleId } } }, token).ConfigureAwait(false);
        if (appState.ValueKind != JsonValueKind.Number || !appState.TryGetInt32(out int state) || state != RunningForegroundAppState)
            throw new InvalidOperationException("Crestron Home is not running in the foreground; do not dispatch a global-coordinate click.");
        // Re-read after screenshot latency. Click coordinates are global screen points from this exact hierarchy.
        var hierarchy = await ReadAsync(token).ConfigureAwait(false);
        var target = resolve(hierarchy);
        byte[] xml = Encoding.UTF8.GetBytes(hierarchy.Xml);
        string sourceFile = Next("click-target") + ".xml";
        await WriteNewAsync(sourceFile, xml, token).ConfigureAwait(false);
        await RecordAsync("input-intent", new
        {
            Selector = selector, Method = "macos: click", target.Bounds, target.X, target.Y,
            SliderTrack = track, RequestedFraction = fraction,
            SourceFile = Path.GetFileName(sourceFile), SourceSha256 = Convert.ToHexStringLower(SHA256.HashData(xml)),
            Utc = DateTimeOffset.UtcNow
        }, token).ConfigureAwait(false);
        // Do not resolve or click an element ID: XCTest's element-based display resolution can abort WDA.
        await CommandAsync(HttpMethod.Post, "execute/sync",
            new { script = "macos: click", args = new[] { new { x = target.X, y = target.Y } } }, token).ConfigureAwait(false);
        await RecordAsync("input-returned", new { Utc = DateTimeOffset.UtcNow }, token).ConfigureAwait(false);
    }

    /// <summary>Only reads are repeated. The deadline is a tooling observation budget, not a driver acceptance threshold.</summary>
    public async Task<MacHierarchy> WaitAsync(Func<MacHierarchy, bool> predicate, TimeSpan timeout, CancellationToken token = default)
    {
        if (timeout <= TimeSpan.Zero || timeout > TimeSpan.FromMinutes(5)) throw new ArgumentOutOfRangeException(nameof(timeout));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(timeout);
        while (true)
        {
            var state = await ReadAsync(deadline.Token).ConfigureAwait(false);
            if (predicate(state)) return state;
            await Task.Delay(250, deadline.Token).ConfigureAwait(false);
        }
    }

    /// <summary>App feedback and independently observed hardware/processor state must both equal the target.
    /// Always attempts restoration with an independent cleanup deadline. Both failures are preserved.</summary>
    public async Task VerifyBinaryControlAsync(Func<CancellationToken, Task<bool>> readIndependentState,
        Func<bool, CancellationToken, Task> setStateAndVerifyUi, Func<CancellationToken, Task> restoreHome,
        CancellationToken token = default)
    {
        bool initial = await readIndependentState(token).ConfigureAwait(false);
        await RecordAsync("initial-state", new { On = initial }, token).ConfigureAwait(false);
        Exception? failure = null;
        var cleanupErrors = new List<Exception>();
        try
        {
            await setStateAndVerifyUi(!initial, token).ConfigureAwait(false);
            if (await readIndependentState(token).ConfigureAwait(false) != !initial)
                throw new InvalidOperationException("Independent device state disagrees with Mac UI feedback.");
            await CaptureAsync("changed", token).ConfigureAwait(false);
        }
        catch (Exception error) { failure = error; }
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        try
        {
            // The setter must inspect fresh state and issue an explicit target-state command, never blindly toggle.
            await setStateAndVerifyUi(initial, cleanup.Token).ConfigureAwait(false);
            if (await readIndependentState(cleanup.Token).ConfigureAwait(false) != initial)
                throw new InvalidOperationException("Independent device restoration was not confirmed.");
            await CaptureAsync("restored", cleanup.Token).ConfigureAwait(false);
        }
        catch (Exception error) { cleanupErrors.Add(error); }
        using var homeCleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try { await restoreHome(homeCleanup.Token).ConfigureAwait(false); }
        catch (Exception error) { cleanupErrors.Add(error); }
        await RecordAsync("control-result", new { Passed = failure == null && cleanupErrors.Count == 0,
            Restored = cleanupErrors.Count == 0, Failure = failure?.GetType().Name,
            CleanupFailures = cleanupErrors.Select(e => e.GetType().Name).ToArray() }, CancellationToken.None).ConfigureAwait(false);
        if (failure != null) cleanupErrors.Insert(0, failure);
        if (cleanupErrors.Count > 0) throw new AggregateException("Mac UI control test or restoration failed; inspect retained evidence.", cleanupErrors);
    }

    /// <summary>
    /// Measures a requested normalized level through independent feedback and restores the
    /// complete fixture-defined initial state. The callbacks must verify corresponding UI
    /// feedback and the fixture must capture any remembered level and power state before input.
    /// </summary>
    public async Task VerifyLevelControlAsync<TState>(double targetLevel, double tolerance,
        Func<CancellationToken, Task<TState>> readIndependentState,
        Func<TState, double> getLevel,
        Func<double, CancellationToken, Task> setLevelAndVerifyUi,
        Func<TState, CancellationToken, Task> restoreStateAndVerifyUi,
        Func<CancellationToken, Task> restoreHome,
        CancellationToken token = default)
    {
        if (!double.IsFinite(targetLevel) || targetLevel is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(targetLevel));
        if (!double.IsFinite(tolerance) || tolerance is < 0 or >= 1)
            throw new ArgumentOutOfRangeException(nameof(tolerance));
        ArgumentNullException.ThrowIfNull(readIndependentState);
        ArgumentNullException.ThrowIfNull(getLevel);
        ArgumentNullException.ThrowIfNull(setLevelAndVerifyUi);
        ArgumentNullException.ThrowIfNull(restoreStateAndVerifyUi);
        ArgumentNullException.ThrowIfNull(restoreHome);

        TState initial = await readIndependentState(token).ConfigureAwait(false);
        double initialLevel = ReadLevel(initial);
        if (Math.Abs(initialLevel - targetLevel) <= tolerance)
            throw new ArgumentException("Choose a target level distinct from the initial level within the specified tolerance.", nameof(targetLevel));
        await RecordAsync("initial-level", new { Level = initialLevel, Target = targetLevel, Tolerance = tolerance }, token).ConfigureAwait(false);
        Exception? failure = null;
        var cleanupErrors = new List<Exception>();
        try
        {
            await setLevelAndVerifyUi(targetLevel, token).ConfigureAwait(false);
            double actual = ReadLevel(await readIndependentState(token).ConfigureAwait(false));
            await RecordAsync("observed-level", new { Level = actual }, token).ConfigureAwait(false);
            if (Math.Abs(actual - targetLevel) > tolerance)
                throw new InvalidOperationException("Independent device level disagrees with the requested level.");
            await CaptureAsync("level-changed", token).ConfigureAwait(false);
        }
        catch (Exception error) { failure = error; }

        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        try
        {
            await restoreStateAndVerifyUi(initial, cleanup.Token).ConfigureAwait(false);
            TState restored = await readIndependentState(cleanup.Token).ConfigureAwait(false);
            if (!EqualityComparer<TState>.Default.Equals(initial, restored))
                throw new InvalidOperationException("Complete independent device restoration was not confirmed.");
            await CaptureAsync("level-restored", cleanup.Token).ConfigureAwait(false);
        }
        catch (Exception error) { cleanupErrors.Add(error); }
        using var homeCleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try { await restoreHome(homeCleanup.Token).ConfigureAwait(false); }
        catch (Exception error) { cleanupErrors.Add(error); }
        await RecordAsync("level-control-result", new { Passed = failure == null && cleanupErrors.Count == 0,
            Restored = cleanupErrors.Count == 0, Failure = failure?.GetType().Name,
            CleanupFailures = cleanupErrors.Select(e => e.GetType().Name).ToArray() }, CancellationToken.None).ConfigureAwait(false);
        if (failure != null) cleanupErrors.Insert(0, failure);
        if (cleanupErrors.Count != 0)
            throw new AggregateException("Mac UI level test or restoration failed; inspect retained evidence.", cleanupErrors);

        double ReadLevel(TState state)
        {
            var level = getLevel(state);
            if (!double.IsFinite(level) || level is < 0 or > 1)
                throw new InvalidOperationException("The independent device did not report a normalized level.");
            return level;
        }
    }

    /// <summary>
    /// Restores the complete fixture-defined colour state, including remembered brightness,
    /// colour mode, colour channels and power. Optionally recovers exact zero HSV saturation
    /// feedback before the full restore. Always attempts the full restore, even when recovery
    /// fails or is cancelled. Both operations and exact independent restoration are recorded.
    /// </summary>
    /// <param name="initial">Immutable original state with full value equality, captured before device input.</param>
    /// <param name="readIndependentFullState">Reads and independently verifies all restored device and Home properties.</param>
    /// <param name="restoreFullStateAndVerifyUi">Explicitly restores the original full state and verifies UI feedback.</param>
    /// <param name="zeroSaturationRecovery">Optional, only for observed zero-saturation feedback limitations.</param>
    /// <param name="token">Cancellation for the optional bounded two-minute recovery; full restoration has its own bounded budget.</param>
    public async Task RestoreColorStateAsync<TState>(TState initial,
        Func<CancellationToken, Task<TState>> readIndependentFullState,
        Func<TState, CancellationToken, Task> restoreFullStateAndVerifyUi,
        MacZeroSaturationRecovery? zeroSaturationRecovery = null,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(readIndependentFullState);
        ArgumentNullException.ThrowIfNull(restoreFullStateAndVerifyUi);
        var errors = new List<Exception>();
        if (zeroSaturationRecovery != null)
        {
            try
            {
                zeroSaturationRecovery.Validate();
                using var recoveryDeadline = CancellationTokenSource.CreateLinkedTokenSource(token);
                recoveryDeadline.CancelAfter(TimeSpan.FromMinutes(2));
                await RecoverZeroSaturationAsync(zeroSaturationRecovery, recoveryDeadline.Token).ConfigureAwait(false);
            }
            catch (Exception error) { errors.Add(error); }
        }

        bool restored = false;
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        try
        {
            await verifyOwnership(cleanup.Token).ConfigureAwait(false);
            await restoreFullStateAndVerifyUi(initial, cleanup.Token).ConfigureAwait(false);
            await verifyOwnership(cleanup.Token).ConfigureAwait(false);
            var actual = await readIndependentFullState(cleanup.Token).ConfigureAwait(false);
            if (!EqualityComparer<TState>.Default.Equals(initial, actual))
                throw new InvalidOperationException("Complete independent colour state restoration was not confirmed.");
            restored = true;
            await CaptureAsync("color-restored", cleanup.Token).ConfigureAwait(false);
        }
        catch (Exception error) { errors.Add(error); }
        await RecordAsync("color-restore-result", new { Passed = errors.Count == 0, Restored = restored,
            Errors = errors.Select(e => e.GetType().Name).ToArray() }, CancellationToken.None).ConfigureAwait(false);
        if (errors.Count != 0)
            throw new AggregateException("Mac colour recovery or restoration failed; inspect retained evidence.", errors);
    }

    private async Task RecoverZeroSaturationAsync(MacZeroSaturationRecovery recovery, CancellationToken token)
    {
        var before = await ReadFeedback(token).ConfigureAwait(false);
        await RecordAsync("color-recovery-initial", before, token).ConfigureAwait(false);
        if (before.DeviceSaturation == 0 && before.HomeSaturation == 0)
        {
            await RecordAsync("color-recovery-skipped", new { Reason = "AlreadyZero" }, token).ConfigureAwait(false);
            return;
        }

        RequireActiveColor(before);
        if (Math.Abs(before.DeviceBrightness - before.HomeBrightness) > recovery.BrightnessTolerance)
            throw new InvalidOperationException("Physical and Home brightness disagree before colour recovery.");
        if (before.DeviceSaturation != 0)
        {
            using var setDeadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            setDeadline.CancelAfter(recovery.FeedbackTimeout);
            await verifyOwnership(setDeadline.Token).ConfigureAwait(false);
            await recovery.SetDeviceZeroSaturation(setDeadline.Token).ConfigureAwait(false);
        }

        var physicalZero = await WaitForFeedbackAsync(state =>
        {
            RequireActiveColor(state);
            if (state.DeviceHue != before.DeviceHue)
                throw new InvalidOperationException("Setting zero saturation changed physical hue.");
            if (Math.Abs(state.DeviceBrightness - before.DeviceBrightness) > recovery.BrightnessTolerance)
                throw new InvalidOperationException("Setting zero saturation changed physical brightness.");
            return state.DeviceSaturation == 0;
        }, token).ConfigureAwait(false);
        await RecordAsync("color-recovery-physical-zero", physicalZero, token).ConfigureAwait(false);

        // A polling driver may already have published zero. Avoid an unnecessary brightness change.
        if (physicalZero.HomeSaturation == 0)
        {
            await RecordAsync("color-recovery-synchronized", new { RefreshRequired = false }, token).ConfigureAwait(false);
            return;
        }

        // The refresh must be a distinct positive level on both sides, never a dimmer-off command.
        if (Math.Abs(physicalZero.DeviceBrightness - recovery.RefreshBrightness) <= recovery.BrightnessTolerance ||
            Math.Abs(physicalZero.HomeBrightness - recovery.RefreshBrightness) <= recovery.BrightnessTolerance)
            throw new InvalidOperationException("Choose a distinct nonzero brightness for colour recovery.");

        using (var refreshDeadline = CancellationTokenSource.CreateLinkedTokenSource(token))
        {
            refreshDeadline.CancelAfter(recovery.FeedbackTimeout);
            await verifyOwnership(refreshDeadline.Token).ConfigureAwait(false);
            await recovery.SetHomeBrightnessAndVerifyUi(recovery.RefreshBrightness, refreshDeadline.Token).ConfigureAwait(false);
        }

        var refreshed = await WaitForFeedbackAsync(state =>
        {
            RequireActiveColor(state);
            if (state.DeviceHue != before.DeviceHue)
                throw new InvalidOperationException("Brightness refresh changed physical hue.");
            if (state.DeviceSaturation != 0)
                throw new InvalidOperationException("Brightness refresh changed the zero physical saturation.");
            return state.HomeSaturation == 0 &&
                Math.Abs(state.DeviceBrightness - recovery.RefreshBrightness) <= recovery.BrightnessTolerance &&
                Math.Abs(state.HomeBrightness - recovery.RefreshBrightness) <= recovery.BrightnessTolerance;
        }, token).ConfigureAwait(false);
        await RecordAsync("color-recovery-synchronized", new { RefreshRequired = true, Feedback = refreshed }, token).ConfigureAwait(false);

        async Task<MacColorFeedback> ReadFeedback(CancellationToken ct)
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(recovery.FeedbackTimeout);
            await verifyOwnership(deadline.Token).ConfigureAwait(false);
            var state = await recovery.ReadFeedback(deadline.Token).ConfigureAwait(false);
            ArgumentNullException.ThrowIfNull(state);
            state.Validate();
            return state;
        }

        async Task<MacColorFeedback> WaitForFeedbackAsync(Func<MacColorFeedback, bool> predicate, CancellationToken ct)
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(recovery.FeedbackTimeout);
            while (true)
            {
                // Keep the exclusively owned Mac2 session alive during independent feedback waits.
                await ReadAsync(deadline.Token).ConfigureAwait(false);
                var state = await ReadFeedback(deadline.Token).ConfigureAwait(false);
                if (predicate(state)) return state;
                await Task.Delay(250, deadline.Token).ConfigureAwait(false);
            }
        }

        static void RequireActiveColor(MacColorFeedback state)
        {
            if (!state.DeviceOn || !state.HomeOn || !state.DeviceColorMode || !state.HomeColorMode ||
                state.DeviceBrightness <= 0 || state.HomeBrightness <= 0)
                throw new InvalidOperationException("Zero saturation recovery requires an on, active HSV light in the device and Home.");
        }
    }

    private string Next(string label)
    {
        if (string.IsNullOrWhiteSpace(label) || label.Length > 60 || label.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new ArgumentException("Use a short alphanumeric evidence label.", nameof(label));
        return Path.Combine(root, $"{++sequence:D4}-{label}");
    }
    private Task RecordAsync(string label, object value, CancellationToken token) =>
        WriteNewAsync(Next(label) + ".json", JsonSerializer.SerializeToUtf8Bytes(value), token);
    private static async Task WriteNewAsync(string path, byte[] bytes, CancellationToken token)
    {
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        await file.WriteAsync(bytes, token).ConfigureAwait(false);
        await file.FlushAsync(token).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        disposed = true;
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            if (sessionId != null)
                await transport.SendAsync(HttpMethod.Delete, "session/" + Uri.EscapeDataString(sessionId), null, cleanup.Token).ConfigureAwait(false);
            await RecordAsync("session-closed", new { Utc = DateTimeOffset.UtcNow, SessionDeleted = sessionId != null,
                HostShutdownStillRequired = true }, cleanup.Token).ConfigureAwait(false);
        }
        catch
        {
            await RecordAsync("session-cleanup-failed", new { Utc = DateTimeOffset.UtcNow, HostShutdownStillRequired = true }, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }
}
