# Crestron Home UI tests on an Apple Silicon Mac

## Package version

These APIs are included starting with **TestAdapter 2.4.0**. They are not present
in 2.3.0. Calibrated slider and reversible level controls require **TestAdapter 3.1.0** or later. Complete colour restoration and optional zero-saturation recovery require **TestAdapter 3.2.0** or later. See the [validation record](MacUiValidation.md) for the tested scope.

`CrestronHomeNUnit.Mac` is included in the existing TestAdapter package, alongside
the Android helpers. It targets .NET 10, uses the W3C WebDriver interface supplied
by Appium Mac2, and has no NUnit dependency itself. Consuming tests use NUnit
**5.0.0**, including awaited `Assert.ThrowsAsync` assertions. This is phase-two
testing support: it does not prepare documents, sign, send email or submit to
Crestron. It does not add a requirement to test both Android and Mac.

The Crestron Home iPhone/iPad app on Apple Silicon is the tested application.
Results identify that surface explicitly. They are not physical iPhone/iPad
results. The package does not include Crestron apps, Appium, Xcode or an emulator.
Configure Pro automation is outside this implementation.

## Prerequisites and permissions

Use an Apple Silicon Mac with the Crestron Home app installed and the intended
Home already connected. Setup previously used Home 4.12.11, macOS 27.0, Xcode
27.0, Node 24.21.0, Appium 3.8.0 and Mac2 4.3.5. These are observed versions, not
minimum requirements or promises of compatibility with other versions.

Install Xcode, complete its first launch and review its licence interactively.
Follow the upstream [Mac2 setup guide](https://appium.github.io/appium-mac2-driver/)
for required Accessibility/automation permissions. Grant app Local Network access
where macOS requests it. Keep the desktop **logged in and unlocked** throughout a
job. SSH connectivity does not prove that XCTest can use the desktop. Do not
disable screen-lock policies, reset app permissions or accept licences as part of
a test. No monitor-disconnected or reboot-recovery guarantee is currently made.

In a dedicated tooling directory, the known setup can be installed with:

```sh
npm install --save-exact appium@3.8.0 appium-mac2-driver@4.3.5
npx appium driver list --installed
npx appium driver doctor mac2
```

Keep that directory's lock file. Use its Appium installation consistently; an
unrelated `APPIUM_HOME` can hide the installed driver. Start Appium as the logged-in
GUI user, bind it to `127.0.0.1`, and keep its lifetime scoped to one job. Remote
test runners use an authenticated SSH tunnel with a verified host key:

```sh
ssh -N -L 4727:127.0.0.1:4727 test-user@your-mac
```

Do not expose Appium to the LAN. `MacHttpTransport` accepts loopback endpoints
only, disables redirects and bounds each response and command. The test project
can run on Windows with this tunnel or on the Mac with a .NET 10 SDK. Visual
Studio, VS Code and CI run the **same NUnit project**.

## Job ownership and cleanup

Reserve both the Mac UI and target processor using your existing job coordinator
before starting Appium. No other test or person should operate that app during
the job. The session's `verifyOwnership` callback must verify the reservations
before each command. A private token file is demonstrated in the sample; the
coordinator must create it exclusively and hold the real reservations. Merely
writing a token does not acquire a processor reservation.

The sample [with-appium.sh](../tools/mac/with-appium.sh) wraps a **preconfigured,
job-owned** GUI LaunchAgent and a local test command on the Mac. It refuses an
existing service, a locked desktop or a busy automation port. It holds a job-scoped
`caffeinate -di` assertion against idle system/display sleep, and releases it on
exit. This does not unlock the console or change screen-saver/password policies.
It shuts down only
that service and checks that its ports have closed, even if tests fail. A remote
Windows job needs the same ownership and shutdown arrangement on its Mac host;
deleting the WebDriver session alone may leave XCTest running and block desktop
interaction. Do not kill unrelated XCTest or Appium processes.

Each `MacTestSession` creates a new private evidence directory. It never reuses
previous results. Dispose the session, then stop the owned host service, verify
shutdown and release reservations **only after restoration is confirmed**. An
interrupted job requires reconciliation; do not automatically repeat its clicks.

## Discover and run the sample

To develop against the source project:

```powershell
dotnet test samples/MacUiTests/MacUiTests.csproj -c Release -p:UseSourceMac=true --list-tests
```

Discovery reads no settings and opens no connection. Copy
[profile.example.json](../samples/MacUiTests/profile.example.json) to a private
location and replace all example values. Do not commit profiles, credentials,
screenshots, processor data or ownership files. Metadata must match independently
verified versions and driver/candidate identity; writing it into JSON does not
verify the running driver.

For infrastructure-only room navigation with no driver under test, explicitly
describe that scope in `DriverIdentity` (for example, `Infrastructure-only Mac UI
navigation; no installed driver package under test`) and use the SHA-256 of the
actual loaded `CrestronHomeNUnit.Mac.dll` as `CandidateSha256`. Record the tested
source commit alongside the result. Driver acceptance tests continue to use the
verified installed driver identity and the actual driver candidate package hash.

The job owner sets `CRESTRON_MAC_PROFILE`. Select the explicit test by its full
name; a category filter alone should not be relied on to select explicit tests:

```powershell
$env:CRESTRON_MAC_PROFILE = 'C:/private/mac-profile.json'
dotnet test samples/MacUiTests/MacUiTests.csproj -c Release -p:UseSourceMac=true --filter 'FullyQualifiedName=MacUiTests.RoomTests.RoomCanBeInspectedAndHomeRestored' --logger trx --results-directory C:/private/results
```

In Visual Studio or VS Code, provide the same environment to the test process and
explicitly run that test. To consume the release use TestAdapter 3.2.0 (the sample default)
through `MacAdapterVersion` and omit `UseSourceMac`.

The room sample inspects a visible room and restores Home. It does not operate a
device or prove submission compliance. It intentionally stops on an unknown,
missing or ambiguous layout; automatic scrolling and saved-Home switching are not
implemented. Select/connect the intended Home before the job.

## Driver-specific control tests

Keep device expectations in the driver's own NUnit project. Before any control:

1. Verify the app's selected Home and saved local endpoint against the reserved
   processor, and independently verify installed driver and child identities.
   A matching room or device label alone is insufficient.
2. Capture the initial device state through an independent driver/device API and
   ensure the app agrees. Bind controls to the exact intended device. Review
   literal selectors against retained source; never guess screen coordinates.
3. Run one change, check both UI feedback and independent device state, restore
   the initial state and verify it through both paths. Restore Home afterward.

`MacBinaryControl` provides a fixture-defined on/off mapping. Its setter reads
fresh state and only clicks when a change is needed. `VerifyBinaryControlAsync`
coordinates the test and restoration using fixture-owned independent observation
and UI-setting callbacks:

```csharp
await session.VerifyBinaryControlAsync(
    readIndependentState: ReadOutletStateAsync,
    setStateAndVerifyUi: (target, token) => outlet.SetAsync(session, target, token),
    restoreHome: navigation.HomeAsync,
    token: TestContext.CurrentContext.CancellationToken);
```

`ReadOutletStateAsync` must observe the actual bound device or processor. It must
not read the same Mac UI or return the requested state. The fixture must first
check initial UI/device agreement. Use a dedicated on/off outlet for this sample;
lights with brightness or colour require restoration of **all** changed properties.
The helper does not claim physical feedback from a UI label alone.

For an observed unlabeled native switch, explicitly use
`new MacSelector("XCUIElementTypeSwitch", "", "")`. The empty literal label is
intentional; omitting it is rejected. Exactly one matching actionable switch must
exist. Before every setting operation, require the device's observed page title
and verified binding. For example, a fixture can map the switch values `1` and
`0` to on/off using `new MacBinaryControl(toggle, "1", "0", true, toggle, toggle)`.
These values are observations from Home 4.12.11, not assumptions for every app.

Dispose `MacTestSession` **before** its `MacHttpTransport`; declare the transport
first and the `await using` session second. Keep any independent device client
alive until restoration finishes. The sample follows this lifetime ordering.

Unknown state stops the test. Input failures are not retried. Restoration gets a
separate bounded cancellation scope; its setter must observe current state and
set an explicit target, not blindly toggle. Both the original failure and cleanup
failure remain failures. If restoration cannot be established, retain ownership
for operator reconciliation and do not start another test on that device.

### Mac2 coordinate clicks

On macOS 27.3.1 with Appium 3.8.0 and Mac2 4.3.5, the standard element-ID click
was observed aborting WebDriverAgentMac in XCTest display resolution. The shared
click helper uses the coordinate form of [`macos: click`](https://appium.github.io/appium-mac2-driver/v4/reference/execute-methods/#macos-click)
proactively. It captures pre-input evidence, confirms Crestron Home is running in
the foreground, reads fresh XML again after screenshot latency, and requires
exactly one enabled, visible, positive-size control with finite
coordinates, and checks that its center is within the unique SceneWindow bounds.
The command receives that center in global screen points (including negative
coordinates on secondary displays), without an element ID. Keep Crestron Home
in the foreground and its window uncovered throughout the exclusively owned job;
the screen point is delivered to the window on top at that point.

The helper records the exact fresh XML, its SHA-256, the selector, rectangle and
center in the evidence and input intent before dispatch. Ownership is checked
again for the command. A single coordinate click is sent; an ambiguous or failed
command stops the operation without falling back to an element-ID click. The
navigation and control fixtures still verify the resulting UI and, for device
controls, independent state before claiming success.

### Calibrated slider tracks and level controls

Use `MacSliderTrack` for an observed slider that accepts a click along its track.
The track defines the exact selector, increasing direction, and the minimum and
maximum track positions as fractions of the accessible control's extent.
Calibrate those positions from the observed app geometry. Both positions must
be strictly inside the element, so a level of zero or one never clicks its
outer boundary. A particular UI may not accept endpoint clicks; only validate
endpoints where their behavior is established.

Repeated anonymous sliders can be scoped to an exact reviewed row. The row
must be identified by its literal ancestor selector and exactly one literal
descendant marker, and the scoped selector must match exactly one actionable
control. If multiple anonymous containers surround the marker, specify its actual
ancestor-relative depth as the third scope argument. For example, with identifiers
from the tested app's own hierarchy:

```csharp
var selector = new MacSelector("XCUIElementTypeSlider", "", "")
{
    Scope = new MacSelectorScope(
        new MacSelector("XCUIElementTypeOther", "observedRow"),
        new MacSelector("XCUIElementTypeStaticText", "observedName", "Bench light"))
};
var track = new MacSliderTrack(selector, MacSliderDirection.LeftToRight, 0.05, 0.95);
await session.SetSliderPositionAsync(track, 0.5, token);
```

The identifiers and calibration above are illustrative. Inspect the actual
target's UI before defining them. The click method uses the same fresh bounds,
foreground, ownership and evidence checks as a button click. It records the
requested normalized fraction and calibration, sends a single coordinate
click, and does not replay it. The caller must verify the resulting level.

Use `VerifyLevelControlAsync<TState>` for a controlled change and restoration.
The fixture supplies an immutable state record with value equality that includes
all state the test changes, such as current and remembered brightness, on/off,
and any changed colour. ReadLevel returns a finite normalized value from zero
to one. The tolerance applies to the requested change, while restoration
requires equality of the complete initial and final independent states.

```csharp
await session.VerifyLevelControlAsync(
    targetLevel: 0.5,
    tolerance: 0.01,
    readIndependentState: ReadLightStateAsync,
    getLevel: state => state.Level,
    setLevelAndVerifyUi: async (level, token) =>
    {
        await session.SetSliderPositionAsync(track, level, token);
        await VerifyDisplayedLevelAsync(level, token);
    },
    restoreStateAndVerifyUi: RestoreLightStateAsync,
    restoreHome: navigation.HomeAsync,
    token: TestContext.CurrentContext.CancellationToken);
```

The fixture must establish initial UI/device agreement and capture the real
remembered brightness before the operation; some lights expose it only when on.
Restore with an independently verified explicit setting operation when a
slider cannot reach the original value exactly. Verify power and remembered
brightness as applicable. Do not infer success from a returned click or a
displayed percentage alone. The helper gives restoration and Home cleanup
independent cancellation budgets and preserves any failure.

### Complete colour restoration and zero-saturation recovery

Colour-capable lights can have independent current and remembered brightness,
hue/saturation, white temperature, power, and stored Home tuning baselines.
The fixture defines an immutable complete state with value equality and reads
it both before input and after restoration. This applies to HSV, RGB and
white-temperature lights via their own fixture implementations.

`MacTestSession.RestoreColorStateAsync<TState>` runs the fixture's explicit full
restoration and verifies independent equality. It can be used as the
`restoreStateAndVerifyUi` callback in `VerifyLevelControlAsync`, or from the
cleanup of a colour-control test. The caller still restores Home navigation
and releases its own reservations. The helper gives full device restoration
a 90-second independent cleanup budget even if an earlier recovery fails.

Some Crestron Home HSV sliders have an observed lowest saturation of 1% even
at the safe left track endpoint. A light may accept exact 0% directly while
remaining on in HSV mode, but Home may retain the earlier value when polling
is disabled. For a driver/device where this was verified and exact zero is
required in the original state, opt into `MacZeroSaturationRecovery`. It
requires the tested device and Home to be on in active HSV mode before the
optional recovery. If both independently already report zero, it skips the
recovery. Otherwise it sets zero directly on the device if necessary and
confirms the exact value while preserving hue, brightness and power. If Home
has not refreshed saturation to zero, the helper issues a single distinct,
positive brightness command through the fixture's normal Home UI control.
It then verifies exact zero saturation and matching brightness from independent
physical and Home feedback. The brightness tolerance applies only to brightness.

```csharp
var recovery = new MacZeroSaturationRecovery(
    ReadFeedbackAsync,                  // Physical and native Home fields
    SetExactPhysicalSaturationZeroAsync, // Device protocol, preserve hue/level/power
    SetHomeBrightnessAndVerifyUiAsync,   // Normal scoped Home slider
    RefreshBrightness: 0.5,             // Must differ from current brightness
    BrightnessTolerance: 0.01,
    FeedbackTimeout: TimeSpan.FromSeconds(30));

await session.RestoreColorStateAsync(
    initialState,
    ReadCompleteIndependentStateAsync,
    RestoreCompleteStateAndVerifyUiAsync,
    recovery,
    token);
```

Capture the original state before UI interaction. The recovery callback is
appropriate only when the original colour state requires exact zero and the
current active HSV state and device binding are independently known. For
nonzero desired saturation or other colour models, omit the recovery and
restore the complete original state using the fixture's supported commands.
If direct zero or feedback refresh fails, the full restore is still attempted
and the error is retained. No command is automatically retried. The fixture
owns protocol, identity, calibration, UI verification and original remembered
state, including native Home active and baseline colour data. The helper
does not change a device's polling configuration or its dimmer-off semantics.

The verified Tapo L530 sequence used exact physical zero in HSV mode, then
a distinct nonzero Home brightness setting to publish the zero feedback before
restoring white temperature, remembered brightness and power. This does not
assume every device or Home firmware requires the same recovery.

## Results and phase boundaries

Normal NUnit/TRX results and attachments are the test result. Private evidence
includes initial state, fresh pre-input XML/PNG, intent before each click,
coordinate-source XML, command-return records, changed/restored captures, and
session-close records.
Capture inventories contain SHA-256 digests and UTC observation times. These are
integrity checks, not signatures or proof that a driver is correct. Screenshot
time and hierarchy-observation time are distinct.

The 20-second readiness waits and transport deadlines are tooling budgets, **not
Crestron response-time requirements**. These helpers do not implement a certified
latency measurement. The existing Android workflow manifest does not automatically
recognize a Mac stage: consume the explicit NUnit fixture as a phase-two project
and retain its results through the normal test pipeline. Phase three remains
unchanged and must not accept unvalidated Mac evidence as an Android result.

## Troubleshooting

* **Mac2 startup timeout:** verify the console is unlocked; inspect original
  Appium/Xcode logs. Do not repeatedly restart a locked desktop or increase the
  timeout to hide missing permissions.
* **No SceneWindow/duplicate control:** retain source and screenshot, confirm the
  app version and frontmost page. Hidden duplicate Dialog trees are excluded.
* **Unknown state or UI/device disagreement:** fail and investigate the driver,
  app and binding; do not increase tolerances or convert the result to a pass.
* **Cleanup failed:** retain all failures and reservations. Stop only owned
  automation and verify the app/device state before resuming.
* **Cannot connect to Home:** diagnose the app's network permission, saved address
  and reachability separately; do not reset or redeploy the processor.

Offline regressions require no Mac or device:

```powershell
dotnet test CrestronHomeNUnit.Mac.Tests/CrestronHomeNUnit.Mac.Tests.csproj -c Release
```

The release build also restores a fresh consumer of the packed adapter and runs
the same regressions against its actual assemblies and XML documentation.
