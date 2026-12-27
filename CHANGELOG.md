# Changelog

## [3.2.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v3.2.0) - 2026-12-27

The Mac UI testing library adds a reusable full colour-state restoration helper. Tests can independently verify the complete original state, including remembered brightness, colour mode and power. For reviewed HSV lights requiring exact zero saturation, an opt-in recovery sets physical zero, confirms it, and uses a distinct nonzero Home brightness command if feedback remains stale. Device-specific state readers, setters, calibration and UI checks remain in the fixture. Recovery failures preserve the independent full restoration attempt and evidence.

The Mac UI testing guide documents how to use the helper for HSV lights and complete restoration for other colour models. This additive API is compatible with existing Mac fixtures and the established TestAdapter workflow.

## [3.1.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v3.1.0) - 2026-12-26

The Mac UI testing library adds calibrated slider position control for any driver fixture with a reviewed slider layout. A fixture can specify the increasing direction and inner track endpoints, and scope an anonymous control to an exact named accessibility row. Slider clicks share the existing ownership, foreground, fresh hierarchy and single-input evidence checks.

The new level-control helper verifies a requested normalized level using independent feedback and restores the complete initial fixture-defined state. The fixture supplies the appropriate tolerance for the requested change, its own state decoder and an explicit restoration callback. Full value equality is required for restoration.

The Mac UI testing guide describes calibration, scoped selectors, independent readback and restoration. Existing binary controls and navigation remain compatible.

## [3.0.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v3.0.1) - 2026-12-26

Mac UI navigation now uses the Appium Mac2 `macos: click` command with the center of a uniquely matched visible control. This avoids the XCTest display-resolution failure observed when clicking by element ID on macOS 27.3.1. The helper checks foreground state and control bounds, retains the exact hierarchy and input intent, and never replays an uncertain click. Existing Mac fixture APIs and the processor test protocol remain compatible.

The shared room-navigation sample passed on two Apple Silicon Macs running macOS 27.3.1, Xcode 27.3 and Crestron Home 4.12.11. Both runs inspected a room, restored Home and closed the owned automation session and processor reservation. The 58 offline Mac tests passed on each Mac and on Windows. This is infrastructure validation for the navigation helper.

The desktop single-file publishing regression now invokes `dotnet publish` from the repository directory so `global.json` selects the correct SDK on workstations and CI images with multiple .NET SDKs installed. All 412 workstation workflow regression tests passed.

The build also adopts the pinned common Cake, coverage, NuGet package verification and merge-input tooling. Shared merge metadata handling resolves enum attribute constructors against the actual merge input set. Release validation reuse remains explicit and evidence-bound.

## [3.0.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v3.0.0) - 2026-10-19

Workflow plans and app-fixture bindings now select processor rooms by `RoomName`. Package provisioning, installed-target checks, managed-child setup and network observers resolve names inside processor-facing test support. Missing or ambiguous names stop before mutation. Workflow plans and reports do not carry native room IDs; existing device identifiers retain their existing meaning.

This is a breaking source and private-plan change. Recompile consumers, replace numeric room selectors with the intended room name, and remove the numeric selector. There is no ID fallback or CI resolver. DevTools 1.27.0 supplies the named processor operations.

Android scenarios share connected-to-the-selected-processor setup and one session with final Home restoration. Recognized app startup connection screens remain unavailable observations until a usable page is observed; they are not gateway status or timing evidence. Cancellable room-extension observations and explicit caller cancellation remain available. Attended physical scenarios can wait without an enclosing elapsed deadline; this does not remove scenario criteria or authorize a physical action.

Workflow transport handling retains bounded child/output settlement and the original process failure diagnostics. Execution and cleanup reserves remain explicit for finite automation phases. Release validation is automated; human-intervention scenarios belong to applicable submission validation, not a publication requirement.

## [2.4.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v2.4.0) — 2026-10-08

Adds Mac UI testing helpers to the existing CrestronHomeNUnit.TestAdapter package. The new CrestronHomeNUnit.Mac assembly provides Appium Mac2 transport, exact accessibility selectors, Home/room navigation, retained screenshot and hierarchy evidence, and binary-control testing with independent device-state verification and restoration.

Includes an explicit NUnit 5 sample for Visual Studio, VS Code and CI, a job-owned Mac host wrapper, and setup, permissions, ownership, cleanup and troubleshooting documentation. Mac tests are ordinary phase-two NUnit fixtures; document preparation and submission remain separate. Existing Android, processor and workflow APIs are unchanged.

Validation includes 42 offline Mac regressions and a fresh-package consumer, plus live Demo-outlet control and restoration and the public room sample on an Apple Silicon Mac running Crestron Home 4.12.11. The live tests used a Windows test runner and an Apple Silicon Mac, with the driver installed on a Crestron MC4-R. They verified independent physical state, retained evidence and automation shutdown. See the [validation record](https://github.com/oznetmaster/CrestronHomeNUnit/blob/main/docs/MacUiValidation.md) and [Mac testing guide](https://github.com/oznetmaster/CrestronHomeNUnit/blob/main/docs/MacUiTesting.md).

## [2.3.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v2.3.0) — 2026-10-07

### Android UI testing

- Added shared room navigation and Home restoration through `OpenRoomAsync` and `RestoreHomeAndCaptureAsync`. Navigation retains the password-masked page and input intent before acting; missing evidence prevents input.
- Streamed validated UI hierarchy XML directly from UIAutomator, removing temporary-file handling that could invalidate a successful capture.
- Fixed saved-endpoint scrolling to use observed padding inside the form. Retries are bounded and require fresh observations and ownership checks. Uncertain input and device-control commands are never replayed automatically.

### Recovery and diagnostics

- Preserved original preparation and navigation errors alongside restoration failures. Failures before the Ready prompt are no longer reported as missing operator acknowledgements.
- Added capture progress, per-read timing and credential-redacted failure details, including the last available masked hierarchy when readiness times out.
- Set the navigation observation budget to 90 seconds and gave Home restoration and its evidence capture separate two-minute budgets. Caller cancellation still takes precedence; these tooling budgets do not change driver performance requirements. Failed restoration remains a failure.

### Network-link timing

Added optional authenticated observation of the processor's network link, preserving workflow reservations and control guards. It measures carrier restoration independently of operator acknowledgement; it neither disconnects equipment nor measures processor power recovery. See [network timing](https://github.com/oznetmaster/CrestronHomeNUnit/blob/main/docs/NetworkLinkTiming.md).

### Build and packaging

Single-file workflow applications now request a fresh build when exact backend assembly bytes are unavailable for optional artifact reuse. File-backed reuse keeps its existing hash checks. The release also includes the package merge resolver and NUnit 5 audit fixes.

NUnit remains 5.0.0. Existing Android controller constructor signatures remain available; the new observation and navigation interfaces are additive.

### Validation

Regression coverage includes navigation, uncertain input, retained failures, workflow ownership, package reuse and a real single-file packaging probe. All 17 network-link timing cases are discoverable in a dedicated NUnit project and run on .NET Framework 4.7.2 and .NET 10 in CI and release validation. These software checks do not establish a completed hardware submission rehearsal or Crestron certification.

## [2.2.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v2.2.0) — 2026-09-29

Installed-driver UI tests can opt in to preparing the app before asking the operator to be ready. The new `OperatorReadiness` binding selects one exact fixture, private inbox, run and request. The fixture can finish compilation, discovery and navigation before displaying Ready, eliminating the subsequent preparation delay.

The runner measures active-work time monotonically and excludes only that validated, pending readiness wait. An operator can return the next morning without exhausting the action budget. External cancellation still works; malformed or mismatched requests fail closed. The prepared test retains processor and emulator reservations while waiting. Tests must refresh their event baselines after Ready, and the runner requires the retained acknowledgement in addition to all existing evidence and restoration checks. No failed physical attempt is automatically replayed.

The metadata handoff is cleared during discovery and omitted for ordinary plans. Use a cooperating fixture with DevTools 1.24.0 or later for the prepared helper and clock-independent action protocol. Existing plans retain their current behavior. NUnit remains 5.0.0; processor execution and driver code are unchanged.

Validation: the offline workflow suite includes overnight readiness, long scheduler gaps, active-time expiry, cancellation, exact request binding and invalid-record checks. Full hardware rehearsal under this opt-in path remains pending; earlier failed attempts remain unchanged.

## [2.1.2](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v2.1.2) — 2026-09-29

Exact Android test selections can now run a mixture of ordinary and Explicit cases. Previously, NUnit adapter 6.3.0's Current execution path omitted the selected Explicit cases when ordinary cases were included. The workflow coverage check rejected the incomplete results, but manual-event tests never reached their operator prompts.

Selected execution now uses the adapter's documented Legacy discovery mode and Relaxed explicit mode with the same generated, pinned exact-name filter. The initial full inventory discovery stays in Current mode. Unselected ordinary and Explicit tests remain excluded. Runs without an exact selection still reject Explicit cases before execution. No device authority, physical prerequisite, restoration check or coverage requirement is relaxed.

Validation: all 349 offline workflow tests passed. A real-adapter regression reproduced the omission before the fix and passed afterwards for ordinary, all-explicit and mixed selections, including duplicate names, filter-like characters in names, and deliberately failing unselected ordinary and Explicit cases. No physical devices were used by these regression tests. Live manual-event execution and a complete submission rehearsal remain to be verified. Earlier incomplete runs remain failed; this release does not rewrite their evidence. NUnit remains 5.0.0 and the processor runner implementation is unchanged.

## [2.1.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v2.1.1) — 2026-09-29

Release workflows can opt in to reusing a stored, uninstalled release package with `releaseCandidate.reuseVerifiedStoredPackage`. The runner verifies its SHA-256 against the pinned candidate, its local manifest identity, and one exact local catalogue entry before installing a new instance. It rejects newer or ambiguous entries, different bytes, changing catalogue state, and any installed package model or alias. Verification runs under the existing processor lease using pinned SSH; it does not upload, delete, renumber or rebuild the release, or reboot the processor.

The retained `actual-reuse.json` records how the package was verified. The existing deployment receipt explicitly distinguishes verified storage reuse from a new import. Reuse is disabled by default; ordinary Debug builds and release deployments retain their existing behavior. CLI failures now include the exception type without exposing arbitrary exception text.

Validation: all 348 offline workflow tests passed, including 20 stored-release checks covering exact bytes, mismatched identity, ambiguous catalogue entries, unsafe paths, concurrent changes and existing instances. Live activation through the new reuse path is pending; these results do not establish a completed submission rehearsal. NUnit remains 5.0.0, and processor runner binaries are unchanged by this workflow fix.

## [2.1.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v2.1.0) — 2026-09-29

Android workflows can now switch between explicitly permitted saved Homes before running a test phase. Set `AllowedStartingHomes` in each Android profile when sequential phases share one emulator. The workflow selects the expected Home, checks its saved local processor address and port, and returns to Home before exposing the session to tests.

Unknown screens, unapproved starting Homes and ambiguous destinations stop without speculative input. Uncertain input is not replayed or reported as restored. Both profiles must use the same emulator reservation. A matching saved address is connection-settings evidence; it does not replace installed-driver or live-route checks.

Android profile equality now compares permitted Home names by value, so independent JSON reads preserve session and final-cleanup checks.

Validation: 159 Android tests passed. Live navigation switched between two saved processor Homes, verified both saved addresses and ports, and returned to the original Home. The downstream DevTools regression suite passed all 1,680 tests. These checks establish navigation and integration behavior, not a completed driver submission rehearsal. Processor execution remains on NUnit 5.0.0; this release does not change the processor runner.

## [2.0.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v2.0.0) — 2026-09-28

Processor test packages now default to released NUnit 5.0.0 while continuing to target .NET Framework 4.7.2. This is a major tooling update because NUnit 5 changes assertion APIs: await ThrowsAsync, CatchAsync and DoesNotThrowAsync, including before reading returned exception properties. Existing NUnit 4 projects can explicitly set ProcessorNUnitVersion=4.6.1; keep the test project's framework version aligned with its package host.

The embedded runner uses NUnit 5's cooperative cancellation API. It checks dependency expansion before setup and rejects any prerequisite outside the requested suite or selected tests, preventing an excluded Live test from being pulled into an ordinary run.

Framework self-tests use the final NUnit 5 source, retaining documented writable-file and repeated-discovery adaptations. Compiler tests use the exact original public NUnit metadata inside merged packages, with their assertions unchanged. The disposed-event and stream-comparison fixes now come from upstream. A separate unmodified diagnostic suite and its failures remain documented.

Validation: all 523 tooling tests passed. Packaged Windows self-tests passed twice (2,480 passed and 58 skipped each round). Processor rounds had no failed tests: 2,477 passed/8 timing warnings/53 skipped, then 2,482 passed/3 warnings/53 skipped. All 34 compatibility tests passed twice; processor cancellation and recovery passed. Generated consumer packages passed twice with NUnit 5 (five tests) and explicitly selected NUnit 4 (two tests). These results are specific to the tested processor/runtime; warnings and skips are not passing tests.

## [1.12.4](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.12.4) — 2026-09-28

Android workflow discovery now accepts NUnit Explicit cases when the plan supplies exact `androidTests.requiredTests` names. Previously, discovery rejected these cases before the explicitly selected tests could execute. Runs without an exact selection continue to reject Explicit cases; ignored and invalid discovery entries remain errors.

The full discovery inventory and selected/excluded partition remain retained. Results must still match the selected cases exactly and pass without skipped cases. This change does not turn a selected subset into complete-project coverage or authorize physical device actions.

Validation: all 328 offline workflow tests passed, including selected Explicit execution and rejection without exact selection. No new physical-device validation is claimed. NUnit remains 4.6.1.

This release also retains the corrected NuGet README links and package release-note metadata published in the 1.12.3 documentation-only adapter patch.

## 1.12.3 — 2026-09-25

NuGet-only documentation patch: repair adapter README links and include release notes in package metadata. Runtime binaries are unchanged from 1.12.2; the existing GitHub release is unchanged.

## [1.12.2](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.12.2) — 2026-09-25

Saved-endpoint inspection now selects the configured Home's menu in either the grid or list view of My Systems. Previously, list view had no matching menu selector, and multiple grid cards made the global selector ambiguous. The navigator continues to reject duplicate Home names, missing menus and disabled controls.

Validation: 145 Android toolkit tests passed, including grid/list selection and rejection of another Home's menu. A focused hardware check with two saved Homes in list view verified the intended local endpoint and restored Home. This validates endpoint navigation, not physical device controls.

## [1.12.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.12.1) — 2026-09-19

Fix installed-driver test phases that stopped at candidate verification despite a matching installed package. The workflow, CLI and Visual Studio adapter now consume CrestronHomeDevTools 1.13.1, which resolves full processor catalogue IDs to the correct extracted-payload directory and checks their version against the candidate.

Validation includes the workflow and adapter regression suites, a build against the published dependency package, and a hardware run of selected read-only Android fixtures. The hardware run verified the unchanged candidate before and after testing, restored Home, removed its declared temporary child and released both reservations. It does not establish coverage of every control or recovery path.

NUnit remains 4.6.1. No processor host behavior or driver under test is changed by this patch. See [installed-driver testing](docs/InstalledDriverTests.md) for the supported scope.

## [1.12.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.12.0) — 2026-09-18

Run selected Android NUnit fixtures against an already-installed driver without rebuilding or redeploying it. The new `installed-tests` CLI command and `InstalledDriverTests.RunAsync` C# entry point verify the selected driver and its extracted package files before and after the test phase.

- Add optional `androidTests.requiredTests` to select exact discovered NUnit case names, including parameter values. Retain the full discovery list and selected/excluded cases; missing, extra, skipped or failed required results fail the stage. Omitting the option continues to require the complete project.
- Verify retained selection settings against hashes captured before execution. Selected runs use producer receipt schema 2; evidence consumers must support and independently verify that selection rather than treating a passing subset as complete-project coverage.
- Reserve the processor and Android session for the dedicated installed-driver phase. Validate the reviewed driver identity, version, catalogue association and pinned package contents, and manage only explicitly declared temporary children.
- Report test outcome, restoration, child cleanup, candidate verification and reservation release separately. Uncertain restoration or cleanup retains reservations for inspection; physical commands are not automatically replayed.
- Raise the adapter/workflow DevTools dependency to 1.9.0 for package-file comparison. NUnit remains 4.6.1 and processor host behavior is unchanged.

Validation: the offline workflow suite and isolated NuGet/CLI acceptance passed, covering selection integrity, installed-phase handling, plan validation and rejection before hardware access. Package checks compared executed assemblies with their archives and used no source-project dependency override. Complete hardware validation of the new dedicated phase remains pending. File and identity checks do not attest running process memory or an uninterrupted driver lifetime.

## [1.11.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.11.1) — 2026-09-18

The Android workflow now preserves and verifies the complete test program used for a run. Previously, evidence consumers could identify the main fixture assembly without detecting a changed dependency or runtime setting.

- Record `producer-manifest.json` and a run-bound `producer-pin.json` after discovery and before execution. The inventory covers all retained assemblies, dependencies, runtime settings, resources and discovery output.
- Compare the retained files, manifest, receipt and discovery against coordinator-held reference hashes after execution. Changed, missing or added files stop the stage before it can report a passing result, including when a dependency and its manifest are replaced together.
- Bound inventory size and reject links, junctions and ambiguous paths. Fixtures must write results to their private evidence directory, leaving the retained `assembly/` directory unchanged.
- Extend isolated NuGet acceptance to execute the dependency-integrity regressions against the packaged Workflow assembly and verify its bytes against the release archive.

Validation: the offline workflow and evidence-integrity tests passed. Isolated package checks exercised Android regressions, workflow integrity checks, adapter discovery, ordinary NUnit consumption and refusal of missing private configuration. Cross-language verification consumed a manifest from the actual .NET implementation using the DevTools Python auditor and rejected an altered NUnit dependency. These checks used no processor, emulator or physical-device commands.

These are retained-file integrity checks, not worker authentication or proof that arbitrary fixture code executed honestly. Consumers must retain trusted pre-execution pins to verify the original test program. Old evidence cannot gain a pre-execution inventory retroactively.

## [1.11.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.11.0) — 2026-09-17

Android UI fixtures can now inspect extension pages whose controls do not fit on one screen. The shared navigation session exposes guarded scrolling in both directions, and saved-processor endpoint verification can reveal the local port on smaller screens.

- Add `CrestronHomeExtensionNavigation.ScrollDownAsync` and `ScrollUpAsync`. Each validates the expected front page and caller assertions, sends one gesture within its observed viewport, and confirms the expected page afterward. Uncertain gestures are never automatically repeated.
- Reject ambiguous, disabled or unusable front-page viewports, open selection overlays, failed assertions and cancellation before sending a scroll.
- Replace the single-scroll assumption in saved-endpoint verification with an observed search of at most eight gestures. Incorrect or ambiguous fields, no progress, an exhausted search and uncertain input fail the check while retaining bounded Home restoration.
- Document fixture responsibilities for complete coverage, edge-clipped accessibility bounds, non-saving cancellation and independent device-state restoration. Scrolling alone does not prove movement, visual correctness or complete page coverage.

Validation: 139 Android regressions passed from source and through an isolated private adapter package. Package acceptance also checked ordinary NUnit API use, workflow discovery, execution guards and the identity of executed assembly bytes. A focused development run on a headless Google Android emulator used a reduced viewport, verified the saved endpoint through two observed scrolls, and inspected all expected labelled controls across two editor views. Independent device state, Home, emulator size, original inventory, temporary-child removal and reservation release were verified. The hardware results cover the exercised development workflow and viewport.

## [1.10.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.10.0) — 2026-09-17

The combined CLI/Test Explorer workflow can now create temporary managed children for an Android test project, pass their actual IDs to fixtures by alias, and remove the children after independently confirmed restoration. Setup and cleanup use the published CrestronHomeDevTools 1.6.0 library under the workflow's existing processor and Android reservations.

- Add optional `androidTests.managedChildren` targets and `AndroidRunContext.RequireManagedDevice(alias)`. The actual driver selected by the workflow supplies the parent identity. Missing, duplicate or unrelated child identities stop the stage; no manually installed child is adopted.
- Preserve failed test results after successful cleanup. Pending configuration, uncertain restoration, lost ownership and incomplete cleanup retain journals and reservations for reconciliation. Existing plans without temporary children keep their previous context format so older fixture packages do not receive an unknown field.
- Reveal room choices with bounded scrolling and require a fully visible choice before tapping. A clipped title behind the navigation bar cannot be used as a successful room selection; uncertain inputs are never automatically repeated.
- Read processor-package metadata from the actual package archive, including ManifestUtil 29 output layouts. Reject missing, misplaced or ambiguous metadata instead of trusting a stale sidecar file.
- Expand isolated adapter acceptance to run all discovered Android regression fixtures using the installed package and compare executed assembly bytes with the archive. The adapter and workflow now depend on DevTools 1.6.0; NUnit remains 4.6.1.

Validation: full workflow and Android regression suites passed. A private adapter candidate passed isolated installation, ordinary NUnit API use, workflow discovery and execution guards. A normal combined CLI workflow passed on a CP4-R with local tests, processor tests, read-only hub tests, an actual Debug driver update, temporary-child commissioning, one selected Android editor Cancel test, independently checked restoration and cleanup. Fresh inventory confirmed the original device identities and rooms were preserved, the owned child/test instance were absent, uploaded test-package storage was removed and reservations were released. Home retained cached catalogue metadata until a later planned reboot. The selected UI test sent no heating-control or schedule-save command. These results cover the selected test and workflow; complete visual coverage remains the consuming fixture's responsibility.

## [1.9.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.9.0) — 2026-09-17

Identify repeated Android controls by the label beside them. `AndroidSelector.SiblingText` selects a button or value only when exactly one non-password sibling under the same immediate parent has the requested text and belongs to the configured application. It can be combined with an ancestor resource ID.

Missing, duplicate, nested or foreign-application labels cannot select a different row. Multiple matching rows remain ambiguous. Taps still capture fresh bounds, run the fixture's page assertion and send at most one input. Fixture-specific labels, physical actions and restoration remain the consuming project's responsibility.

Validation: the complete Android regression suite passed, including labelled-row selection, invalid or ambiguous targets and uncertain-input handling. An isolated consumer restored the private adapter candidate, used the new API in an ordinary NUnit fixture, discovered the workflow and verified its execution guards. These checks cover the shared helpers; each consuming fixture must verify its own physical behavior.

## [1.8.2](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.8.2) — 2026-09-17

Fix final verification and cleanup after long Android UI test stages. The workflow opens a fresh processor configuration connection after confirmed UI restoration and before removing its temporary test instance, instead of depending on a configuration session that may have become idle during the tests.

Processor reservation ownership is checked before and after connecting. A failed connection or ownership check stops that step; device commands are not automatically replayed. Existing candidate identity, source checks, test evidence and restoration requirements remain in force.

Validation: all 245 workflow regression tests passed. A complete development workflow passed desktop tests, processor tests, live reads, the driver update, three Android inspection cases, final driver verification and temporary-instance cleanup. Both reservations were released. Hardware validation covers the exercised development workflow.

## [1.8.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.8.1) — 2026-09-16

Fix room extension inspection when a named tile is below the initial viewport. The UI automation helper searches the observed service area with bounded scrolling and recognizes the compact room title that replaces the large heading after scrolling. Tile taps remain inside the visible area, clear of the toolbar and bottom navigation.

The search stops on an unchanged or repeated viewport, an ambiguous or disabled tile, an unexpected room title, or an uncertain gesture result. Scrolls are never retried after a lost response. A missing tile fails the inspection and still triggers observed Home restoration.

Validation: the complete Android regression suite passed against both source and an isolated adapter package. Package restore, workflow discovery and execution guards also passed. In the minimized Google emulator, a visible room extension was inspected successfully; a missing tile stopped the search and restored Home under both large and compact heading layouts. The checked device state and inventory were preserved and reservations released. Physical control tests were not part of this read-only validation.

## [1.8.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.8.0) — 2026-09-16

Add room and nested-page inspection to the Crestron Home NUnit UI automation library included in the test adapter. Tests can open a named room extension, inspect nested extension pages and verify complete selection lists without choosing an option. Page names, navigation controls and expected values are supplied by each driver's test fixture. Controls are scoped to the front page even when the app retains background pages with identical resource IDs.

The navigation helpers restore the original Home screen after successful checks or assertion failures. Nested pages use explicitly supplied close/cancel controls. Unknown layouts stop navigation; uncertain taps, Back commands and scrolls are never replayed. Selection inspection handles clipped viewport-edge rows while preserving the strict coordinate checks used for input.

Validation: all 91 Android regression tests passed, including against a private packaged adapter. Read-only checks in the minimized Google emulator verified complete selection lists and their selected values for the exercised fixture. Editing was cancelled, Home and checked device settings were preserved, both reservations were released, and all 13 accepted capture pairs matched their retained hashes. Earlier controlled failures also restored Home and preserved checked state. This validates the helpers against an already-installed Debug driver.

## [1.7.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.7.1) — 2026-09-16

Fix saved-connection inspection on portrait Android screens where the local-port field is below the visible area. The navigator first verifies and records the Home name and local address, makes one guarded scroll, then verifies the port. It closes the editor and verifies return to Home even when inspection fails. An uncertain scroll is never repeated.

The setup guide now covers Visual Studio's Android SDK Manager, Windows acceleration, and installing the Crestron Home APK without a Google account. It also explains how to avoid conflicting ADB versions when BlueStacks and Google's emulator share a computer.

Validation: all 67 local Android tests passed. Both read-only sample driver gateway cases passed through a private packaged adapter candidate with Google's Pixel 7 Android emulator minimized. Eight screenshot/hierarchy pairs were verified; gateway state was unchanged, Home was restored and both reservations were released. These results cover a logged-in Windows session and an already-installed Debug driver, not service-session operation.

## [1.7.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.7.0) — 2026-09-16

This is the **first release of Android UI testing support**. A development workflow can now run NUnit tests against the real Crestron Home Android app after its desktop tests, processor tests and gated driver update.

The new **Crestron Home NUnit UI automation library** is included in the `CrestronHomeNUnit.TestAdapter` package. Its test code runs on Windows and requires .NET 10; it communicates with the Android app through ADB. It provides Home and extension-page navigation, checks against visible controls, private screenshots and test results, and verified return to the starting Home screen. The processor and Android session are reserved together so cooperating workflows cannot overlap. Developers supply their own ADB installation, emulator and Crestron Home app.

This release also introduces an optional way to test an already-built Release driver package. The workflow verifies its package hash, driver identity, version and source commit, then uses those exact bytes without rebuilding them. Ordinary workflows continue to build Debug packages.

An existing Debug-version reconciliation problem is fixed: driver manifests named after the output package are now recognized alongside the project-name convention. Custom or ambiguous layouts can specify `manifestPath` explicitly.

Validation: the complete sample driver development workflow passed with the packaged UI automation library, including desktop and processor tests, live reads, the actual-driver update, installed health checks and both Android UI cases. Gateway and room state was preserved, Home was restored and reservations were released. Automated workflow, Android, adapter and isolated-package checks also passed; see [validation details](Validation.md).

Hardware validation for this release covered read-only gateway checks with minimized BlueStacks in a logged-in Windows session. Physical UI controls, service-session operation and exact Release-candidate hardware validation were not established by those checks.

## [1.6.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.6.0) — 2026-09-16

Add explicit shared-driver reboot scope for removing temporary V1 instances. Existing plans retain their previous behavior.

- Allow `testPackage.additionalRemovalRebootDeviceIds` only with explicitly authorized removal reboots. The reported scope must exactly match the selected instance and reviewed additional IDs.
- Remove only the selected temporary instance. Require the additional instances to retain their identities, room assignments, versions, loading state and reported configuration after reboot.
- Use published DevTools 1.4.0 for the workflow and Test Explorer adapter.
- Document successful sample driver installed-room Auto/Manual/Auto restoration and the complete deliberately failing production-driver workflow with verified previous-code restoration. The original failed result remains failed.

Validation: plan validation, serialization and preservation guards have automated coverage. V1 driver initial installation and removal were verified on the development MC4-R with two configuration-aware reboots and existing instances preserved. Initial startup verification was resumed read-only after a timeout; no install or reboot command was repeated. This is hardware evidence with assisted verification, not a claim that that complete cycle ran unattended.

## [1.5.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.5.0) — 2026-09-15

Add an opt-in, guarded code rollback policy for completed failed installed-driver checks. Current configuration is preserved; saved settings and refresh tokens are never replayed.

- Require an exact existing driver target, known previous package and SHA-256, a driver-specific read-only configuration-compatibility verifier, and post-rollback health checks. Initial configuration and reboot workflows cannot enable rollback.
- Capture previous bytes and the complete driver/child identity scope before upgrade. Verify the upgraded version, unchanged identities and configuration compatibility before importing and again before swapping.
- Require a single eligible instance and an explicit reboot-free swap completion. Missing responses, extra targets, changed configuration, unknown execution, incomplete physical restoration and failed cleanup prevent automatic recovery. Commands are never automatically repeated.
- Keep the shared processor reservation and exclusive execution marker until the previous version, configuration identity, scope and health are all verified. Preserve the original failed workflow result even after successful restoration.

Validation: workflow tests cover stage selection, durable-intent failures, cancellation, execution-marker retention, compatibility/identity changes, eligibility drift, lost responses and required swap completion. The real backend passed on a temporary MC4-R Entity V2 host: prior-package/configuration capture, upgrade, older-code restoration, configuration and health verification, host/archive removal and lease release. No production driver or token was rolled back. The complete deliberately failing production-driver workflow was not exercised; each production driver requires its own reviewed verifier.

## [1.4.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.4.0) — 2026-09-15

Add optional installed-device control testing with independent physical observation and restoration, and explicit reuse of retained workflow packages.

- `deployedControls` captures a device's current state through a private read-only probe, issues an absolute command, verifies the driver's command-completion counter and independently observes the physical result. Cleanup restores and verifies the original state within a separate deadline.
- Require exact device/model/physical identity, root-driver ancestry and version. Uncertain command completion, overlap, restart or restoration retains the processor reservation for investigation. Boolean devices can use distinct absolute On/Off commands; arbitrary parameterized setters require driver-specific validation.
- Save private control intent and restoration evidence before mutation. New shared execution guards keep cooperating test and management tools from overlapping the control cycle.
- `artifactReuse` verifies a successful previous run, released lease, source identity, build inputs, driver identity and retained package SHA-256. Every required test stage runs again. An equal/newer catalogue version causes a fresh Debug build; corrupt evidence stops the run.
- Resolve DevTools 1.3.0 from NuGet. Official NUnit 4.6.1 remains unchanged.

Validation: 151 workflow regressions passed, including a retained-artifact path that succeeds with a deliberately unbuildable project. The sample outlet driver hardware workflow passed 71 local tests, 71 processor tests, three processor live tests and four installed checks, including physical outlet control and restoration. The temporary instance and archive were removed and the reservation released. Cross-processor reuse has not yet been hardware-validated. Automatic rollback is not enabled by this release.

## Offline release workflow support — 2026-09-15 (no binary release)

- Add an explicit manual hardware-check override with a required reason and exact-source workflow evidence, covering an unavailable processor or local GitHub runner.
- Independently require configured GitHub-hosted validation and preserve other release checks. No runner, host or NuGet version changes.

## Discovery-based source tooling — 2026-09-15 (no binary release)

- Generate package suites without duplicated expected-count fields by default, while preserving an explicitly requested positive count.
- Add reusable source-to-execution and source-to-package coverage checks, including multiple test assemblies, custom suite names, distinct live/control categories and duplicate parameter display names.
- These source tools preserve live-test exclusion and existing Windows/processor execution boundaries. No runner, host or NuGet version changes.
- Correct hardware-CI template cleanup requirements and document release preflight gates without requiring new branch rules.

## [1.3.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.3.0) — 2026-09-15

Add optional automatic storage cleanup for successful CI test runs, while preserving manual deployments.

- `removeTestPackageAfterSuccessfulRun` removes only this workflow's uploaded test archive after all requested stages pass and its test instance is confirmed removed. It requires `removeTestInstanceAfterRun` and defaults to false.
- Capture pre-existing storage paths before upload; preserve those paths and every package still referenced by an installed model or alias. Verify exact package identity, version and SHA-256 against the retained build, and save a backup and operation evidence before deletion.
- Hold the shared processor reservation and execution marker throughout removal and catalogue refresh. Uncertain cleanup retains the reservation for inspection; no command is automatically replayed.
- Free storage and remove persisted catalogue references without rebooting. Home may retain a cached catalogue entry until its next planned reboot; workflow results report this explicitly.
- Retain original package filenames in separate processor/actual artifact folders, so deployments no longer create generic `processor.pkg` or `actual.pkg` names.
- Management requests use the configured workflow stage deadline, avoiding the shorter default HTTP timeout during slow activation.

Validation: 100 desktop workflow regressions passed. A complete MC4-R test-only run passed 47 local tests, 47 processor tests and three read-only live tests, then automatically removed its instance and hash-verified archive and released the reservation. All 14 pre-existing storage paths were protected. No actual driver was updated and no reboot was requested. An earlier activation timeout was reconciled separately and is not counted as a successful end-to-end run.

## [1.2.2](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.2.2) — 2026-09-15

Patch release fixing Debug version collisions in the CLI and Visual Studio Test Explorer workflow when a newer build has been deployed manually.

- Reconcile standard project manifests with the highest matching catalogue revision before building, under the shared processor lease. Preserve the source major/minor/patch version; the normal build script allocates the next Debug revision.
- Verify the built driver's identity and fresh version before upload, and check again for conflicting catalogue versions before deployment. Newer release versions, unreadable matching versions and exhausted counters require deliberate correction.
- Preserve manifest formatting, UTF-8 BOM and unrelated values. Custom manifest layouts continue to require explicit counter management.
- Include the reusable private hardware-CI bridge template and setup documentation published since 1.2.1. These cover exact-source GitHub App checks, approved source selection, release preflight and adding projects.

Validation: 73 desktop workflow regressions passed. A complete MC4-R test-only run started with source revision zero, reconciled catalogue baseline 1.1.1.5, built 1.1.1.6 and passed 69 local plus 69 processor tests. Its temporary test instance was removed and the processor lease released. No actual-driver update was attempted in this validation.

## Automatic hardware-check template — 2026-09-15 (no package release)

- Add a reusable private orchestration template with exact-source hosted-test gates, approved PR selection, GitHub App reporting and sequential processor execution.
- Cover independent library changes and collection package definitions separately, with original dependency pins retained for collection checks.
- Document one-time App provisioning, adding projects, required-check policy and release-generated source validation. Include offline policy tests and generic release-check scripts.

## Hardware CI documentation — 2026-09-15 (no package release)

- Record successful GitHub runner service executions through the published adapter, including temporary-instance cleanup and lease release.
- Document service account provisioning, pinned helper sources, short packaging paths, Debug revision persistence and target-specific test filters.

## [1.2.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.2.1) — 2026-09-15

- Preserve separate local TRX files for every target framework, combine their required outcomes and show every framework's results in Test Explorer. A passing target cannot hide another target's failure or overwrite its evidence.

- Allow workflow health checks to follow the actual driver's newly assigned instance ID, supporting initial installation without a pre-existing device ID.
- Add optional private initial-configuration input for unconfigured actual drivers. Snapshot inputs before processor access, validate advertised writable items, preserve configured instances, and withhold values from evidence. Configuration commands are never retried automatically.

## [1.2.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.2.0) — 2026-09-14

- Publish the stable `CrestronHomeNUnit.TestAdapter` NuGet package, including automatic workflow-manifest copying and a package-based sample. Consume released CrestronHomeDevTools 1.1.0; no adjacent source checkout is required.
- Verify clean package installation, offline discovery and failure without private settings in hosted CI and release builds. Publish the adapter through package-scoped NuGet Trusted Publishing; processor packages remain GitHub assets only.

- Add a .NET 10 VSTest adapter for running the gated processor workflow from Visual Studio Test Explorer. Discovery reads a public manifest offline; execution uses private settings and the shared workflow backend, reports individual local/processor/live/installed-driver results, and requests cooperative cancellation.
- Reject recursive workflow execution from a workflow's own local test stage.
- Add a sample workflow container and [Test Explorer setup guide](docs/VisualStudioTestExplorer.md).
- Validate the adapter through VSTest and a real MC4-R sample outlet driver workflow: 148 individual tests passed, actual driver updated, test host removed and lease released.
- Document self-hosted GitHub Actions hardware testing for other developers, with a private-repository example and checkout-relative private plan wrapper.
- Share processor lease protection with standalone CLI test runs, the Windows runner, updated Home tile execution and DevTools mutations/build deployment. Add bounded workflow busy waits and explicit CLI reservation/release commands for manual Configure sessions; reject release during active tests.
- Validate desktop/tile exclusion on MC4-R with 69 processor and 35 tile lifecycle test passes, temporary-instance removal, and a build deployment that refused a held reservation then verified import without changing installed instances.

## [1.1.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.1.0) — 2026-09-14

- Use Home's configuration reboot operation after a confirmed V1 swap. An immediate SSH console reboot did not retain the staged driver version during validation; standalone SSH reboot remains a separate command.

- Fix V1 update sequencing: wait for the exact driver-swap completion event, validate reboot/reconfiguration requirements, and request reboot once. A missing event or lost update response never implies permission to reboot. Found during hardware validation.

### Development workflow

- Add opt-in processor reboot authorization, durable reboot evidence, fresh authenticated connections, discovery refresh and lease revalidation for V1 development. Never replay updates or use reboot as a timeout fallback. Add explicit per-package installation/removal reboot policies and simulated regression coverage; the V1 driver update/reboot cycle has now passed unattended hardware validation; initial-install/removal reboot paths remain hardware-unverified.

- Document the complete CI development cycle, LAN agents, private configuration, retained artifacts, live-test gates, installation/update readiness and cleanup, with reusable example plans in [ContinuousIntegration.md](docs/ContinuousIntegration.md).

- Added the optional CLI workflow backend: local tests, immutable Debug packages, SFTP import, install/update readiness, processor/live gates, actual-driver update and read-only installed-device checks.
- Preserve per-stage evidence and retain uncertain executions, activations and requested cleanup under a processor workflow lease.
- Close the deployment gate if stage evidence cannot be saved.
- Validate a complete gated sample outlet driver processor workflow, including automatic test-instance removal, without manual intervention.

- CLI readiness waits for a newly installed/restarted test service and rediscovers changed ports before connecting, without replaying test runs.

- Add a .NET 10 processor-test CLI and shared authentication client, with CI result files, explicit manual-suite selection and incomplete-run exit codes.

## [1.0.2](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.0.2) — 2026-09-12

[Compare changes][1.0.2]

### Fixed

- Share runner test inputs across suites in the same processor package, preserving the selection when switching between unit, read-only live and control tests. Keep other processors and packages isolated, migrate compatible saved selections, and preserve explicit clearing.

## [1.0.1](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.0.1) — 2026-09-12

[Compare changes][1.0.1]

### Fixed

- Refresh discovered package addresses and ports before connecting, and recover dropped connections after package restarts or redeployments.
- Update connected packages through Find packages without retaining a duplicate stale endpoint. Preserve previous results and never replay tests during reconnection.
- Prevent ILRepack from combining unrelated private resource helpers or compiler-generated anonymous types across dependencies, which could corrupt JSON payloads and error handling on the processor.

### Validation and documentation

- Add regression coverage for endpoint changes and recovery, including ambiguous/missing packages, retained results and explicit disconnect.
- Validate the merge corrections with 233 offline and six live a client library tests passing on a processor.
- Update runner behavior and upgrade instructions; include this changelog and validation history in the documentation archive.

## [1.0.0](https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.0.0) — 2026-09-11

[Compare changes][1.0.0]

- Initial Windows runner with mDNS package discovery, processor authentication, suite/test selection, private inputs, results and saved preferences.
- Self-contained .NET 10 Windows distribution and net472 NUnit Test Host with standalone Home tiles in the Utility category.
- Shared SDK for packaging NUnit test assemblies, Visual Studio build/deployment support, and documentation and third-party license notices.

[1.0.1]: https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.0.1
[1.0.0]: https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.0.0

[1.0.2]: https://github.com/oznetmaster/CrestronHomeNUnit/releases/tag/v1.0.2
