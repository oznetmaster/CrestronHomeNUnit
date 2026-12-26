// Copyright (c) 2026 Neil Colvin. MIT licensed.
using System.Net;
using System.Text.Json;
using NUnit.Framework;

namespace CrestronHomeNUnit.Mac.Tests;

public sealed class MacTests
{
    private string root = null!;
    private static readonly MacSelector Control = new("XCUIElementTypeButton", "power", "Demo");
    private static readonly MacTestIdentity Identity = new("192.0.2.1", "demo-driver", new string('a', 64), "4.12.11", "27.0");
    internal const string Button = "<XCUIElementTypeButton identifier='power' label='Demo' enabled='true' x='10' y='20' width='20' height='20' selected='false'/>";
    internal static string Window(string body) => "<AppiumAUT><XCUIElementTypeWindow identifier='SceneWindow' x='0' y='0' width='1024' height='768'>" + body + "</XCUIElementTypeWindow></AppiumAUT>";
    [SetUp] public void Setup() => root = Path.Combine(TestContext.CurrentContext.WorkDirectory, "mac-offline-" + Guid.NewGuid().ToString("N"));
    [TearDown] public void Cleanup() { if (Directory.Exists(root)) Directory.Delete(root, true); }

    [Test] public void HiddenDuplicateDialogIsExcluded()
    {
        string xml = Window(Button).Replace("</AppiumAUT>", "<XCUIElementTypeDialog identifier='SceneWindow'>" + Button + "</XCUIElementTypeDialog></AppiumAUT>");
        Assert.That(new MacHierarchy(xml).Require(Control).Label, Is.EqualTo("Demo"));
    }
    [Test] public void DuplicateControlsAreRejected() => Assert.Throws<InvalidOperationException>(() => new MacHierarchy(Window(Button + Button)).Require(Control));
    [TestCase("enabled='true'", "enabled='false'")]
    [TestCase("width='20'", "width='0'")]
    [TestCase("height='20'", "height='NaN'")]
    [TestCase("enabled='true'", "enabled='true' visible='false'")]
    public void NonActionableControlsAreRejected(string before, string after) =>
        Assert.Throws<InvalidOperationException>(() => new MacHierarchy(Window(Button.Replace(before, after))).Require(Control));
    [Test] public void MissingWindowIsRejected() => Assert.Throws<InvalidDataException>(() => new MacHierarchy("<AppiumAUT/>"));
    [Test] public void MultipleWindowsAreRejected() => Assert.Throws<InvalidDataException>(() => new MacHierarchy(Window(Button).Replace("</AppiumAUT>", "<XCUIElementTypeWindow identifier='SceneWindow'/></AppiumAUT>")));
    [Test] public void DtdIsRejected() => Assert.Throws<System.Xml.XmlException>(() => new MacHierarchy("<!DOCTYPE foo [<!ENTITY e 'x'>]>" + Window(Button)));
    [TestCase("A'B")][TestCase("A\"B")][TestCase("A'B\"C")][TestCase("' or 1=1 or '")]
    public void SelectorLabelsAreLiterals(string label)
    {
        var node = new System.Xml.Linq.XElement("XCUIElementTypeButton", new System.Xml.Linq.XAttribute("identifier", "power"),
            new System.Xml.Linq.XAttribute("label", label), new System.Xml.Linq.XAttribute("enabled", "true"),
            new System.Xml.Linq.XAttribute("width", "20"), new System.Xml.Linq.XAttribute("height", "20"));
        Assert.That(new MacHierarchy(Window(node.ToString())).Require(Control with { Label = label }).Label, Is.EqualTo(label));
    }
    [Test] public void TypeInjectionIsRejected() => Assert.Throws<ArgumentException>(() => _ = (Control with { ElementType = "XCUIElementTypeButton//*" }).XPath);

    [Test] public void AnonymousControlRequiresExplicitEmptyLabel()
    {
        Assert.Throws<ArgumentException>(() => _ = new MacSelector("XCUIElementTypeSwitch", "").XPath);
        const string control = "<XCUIElementTypeSwitch identifier='' label='' value='1' enabled='true' width='41' height='25'/>";
        var selector = new MacSelector("XCUIElementTypeSwitch", "", "");
        Assert.That(new MacHierarchy(Window(control)).Require(selector).Value, Is.EqualTo("1"));
        Assert.Throws<InvalidOperationException>(() => new MacHierarchy(Window(control + control)).Require(selector));
    }

    [Test] public void BinaryControlRejectsUnknownState()
    {
        var mapping = new MacBinaryControl(Control, "On", "Off", false, Control, Control);
        Assert.Throws<InvalidOperationException>(() => mapping.Read(new MacHierarchy(Window(Button))));
    }
    [Test] public void BinaryControlRejectsIdenticalStates()
    {
        var mapping = new MacBinaryControl(Control, "Demo", "Demo", false, Control, Control);
        Assert.Throws<ArgumentException>(() => mapping.Read(new MacHierarchy(Window(Button))));
    }
    [Test] public async Task SettingExistingStateDoesNotClick()
    {
        var transport = new Fake();
        await using var session = await Open(transport);
        await new MacBinaryControl(Control, "On", "Demo", false, Control, Control).SetAsync(session, false);
        Assert.That(transport.Clicks, Is.Zero);
    }
    [Test] public async Task WaitCancellationDoesNotSendInput()
    {
        var transport = new Fake();
        await using var session = await Open(transport);
        using var cancel = new CancellationTokenSource(); cancel.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => session.WaitAsync(_ => false, TimeSpan.FromSeconds(1), cancel.Token));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [Test] public async Task InvalidScreenshotPreventsInput()
    {
        var transport = new Fake { InvalidScreenshot = true };
        await using var session = await Open(transport);
        await Assert.ThrowsAsync<InvalidDataException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }

    [Test] public async Task ClickRetainsEvidenceBeforeSingleInput()
    {
        var transport = new Fake();
        await using var session = await Open(transport);
        transport.BeforeClick = () => Assert.That(Directory.GetFiles(root, "*-input-intent.json"), Has.Length.EqualTo(1));
        await session.ClickAsync(Control);
        Assert.That(transport.Clicks, Is.EqualTo(1));
        Assert.That(transport.ClickPayloads.Single(), Is.EqualTo("{\"script\":\"macos: click\",\"args\":[{\"x\":20,\"y\":30}]}"));
        Assert.That(transport.Requests.Any(p => p.EndsWith("/elements") || p.EndsWith("/click")), Is.False);
        Assert.That(Directory.GetFiles(root, "*.png"), Has.Length.EqualTo(1));
        using var inventory = JsonDocument.Parse(File.ReadAllText(Directory.GetFiles(root, "*-before-click.json").Single()));
        var xml = File.ReadAllBytes(Directory.GetFiles(root, "*-before-click.xml").Single());
        Assert.That(inventory.RootElement.GetProperty("XmlSha256").GetString(), Is.EqualTo(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(xml))));
        using var intent = JsonDocument.Parse(File.ReadAllText(Directory.GetFiles(root, "*-input-intent.json").Single()));
        var source = File.ReadAllBytes(Path.Combine(root, intent.RootElement.GetProperty("SourceFile").GetString()!));
        Assert.That(intent.RootElement.GetProperty("SourceSha256").GetString(), Is.EqualTo(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(source))));
        Assert.That(intent.RootElement.GetProperty("X").GetDouble(), Is.EqualTo(20));
        Assert.That(intent.RootElement.GetProperty("Y").GetDouble(), Is.EqualTo(30));
        Assert.That(Directory.GetFiles(root, "*-input-returned.json"), Has.Length.EqualTo(1));
    }
    [Test] public async Task CoordinatesComeFromFreshSourceAfterScreenshot()
    {
        int reads = 0;
        string freshButton = Button.Replace("x='10'", "x='80.5'").Replace("y='20'", "y='100.25'").Replace("width='20'", "width='41'").Replace("height='20'", "height='25'");
        var transport = new Fake { Source = () => Window(++reads == 1 ? Button : freshButton) };
        await using var session = await Open(transport);
        await session.ClickAsync(Control);
        Assert.That(transport.ClickPayloads.Single(), Is.EqualTo("{\"script\":\"macos: click\",\"args\":[{\"x\":101,\"y\":112.75}]}"));
        Assert.That(File.ReadAllText(Directory.GetFiles(root, "*-click-target.xml").Single()), Does.Contain(freshButton));
        Assert.That(reads, Is.EqualTo(2));
    }
    [Test] public async Task AmbiguousFreshHierarchyPreventsInput()
    {
        int reads = 0;
        var transport = new Fake { Source = () => Window(++reads == 1 ? Button : Button + Button) };
        await using var session = await Open(transport);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [TestCase("x='10'", "")]
    [TestCase("x='10'", "x='NaN'")]
    [TestCase("y='20'", "y='Infinity'")]
    [TestCase("width='20'", "width='-1'")]
    [TestCase("height='20'", "height='0'")]
    [TestCase("enabled='true'", "enabled='false'")]
    [TestCase("enabled='true'", "enabled='true' visible='false'")]
    [TestCase("x='10'", "x='1024'")]
    [TestCase("y='20'", "y='-20'")]
    [TestCase("x='10' y='20' width='20'", "x='1.7976931348623157e308' y='20' width='1.7976931348623157e308'")]
    public async Task UnsafeFreshTargetPreventsInput(string before, string after)
    {
        string bad = Window(Button.Replace(before, after));
        int reads = 0;
        var transport = new Fake { Source = () => ++reads == 1 ? Window(Button) : bad };
        await using var session = await Open(transport);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [Test] public async Task InvalidWindowBoundsPreventInput()
    {
        var transport = new Fake { Source = () => Window(Button).Replace("width='1024'", "width='NaN'") };
        await using var session = await Open(transport);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [TestCase(0)][TestCase(3)]
    public async Task NonForegroundAppPreventsCoordinateInput(int state)
    {
        var transport = new Fake { AppState = state };
        await using var session = await Open(transport);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [Test] public async Task NegativeGlobalCoordinatesOnSecondaryDisplayArePreserved()
    {
        var transport = new Fake { Source = () => Window(Button.Replace("x='10'", "x='-100'")).Replace("x='0'", "x='-1024'") };
        await using var session = await Open(transport);
        await session.ClickAsync(Control);
        Assert.That(transport.ClickPayloads.Single(), Is.EqualTo("{\"script\":\"macos: click\",\"args\":[{\"x\":-90,\"y\":30}]}"));
    }
    [Test] public async Task FailedInputIsNeverReplayed()
    {
        var transport = new Fake { FailClick = true };
        await using var session = await Open(transport);
        await Assert.ThrowsAsync<IOException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.EqualTo(1));
        Assert.That(Directory.GetFiles(root, "*-input-returned.json"), Is.Empty);
        Assert.That(transport.Requests.Any(p => p.EndsWith("/click")), Is.False);
    }
    [Test] public async Task ChangedControlAfterScreenshotPreventsInput()
    {
        var transport = new Fake { ChangeAfterScreenshot = true };
        await using var session = await Open(transport);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [Test] public async Task LostOwnershipPreventsInput()
    {
        bool owned = true;
        var transport = new Fake();
        await using var session = await MacTestSession.OpenAsync(transport, root, Identity,
            _ => owned ? Task.CompletedTask : Task.FromException(new IOException("ownership lost")));
        owned = false;
        await Assert.ThrowsAsync<IOException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [Test] public async Task OwnershipIsRecheckedAfterCoordinateIntentBeforeInput()
    {
        var transport = new Fake();
        await using var session = await MacTestSession.OpenAsync(transport, root, Identity, _ =>
            Directory.Exists(root) && Directory.GetFiles(root, "*-input-intent.json").Length != 0
                ? Task.FromException(new IOException("ownership lost")) : Task.CompletedTask);
        await Assert.ThrowsAsync<IOException>(() => session.ClickAsync(Control));
        Assert.That(transport.Clicks, Is.Zero);
    }
    [Test] public async Task SuccessRestoresDeviceAndHome()
    {
        bool state = false, home = false;
        var targets = new List<bool>();
        await using var session = await Open(new Fake());
        await session.VerifyBinaryControlAsync(_ => Task.FromResult(state), (target, _) => { targets.Add(target); state = target; return Task.CompletedTask; }, _ => { home = true; return Task.CompletedTask; });
        Assert.That(targets, Is.EqualTo(new[] { true, false }));
        Assert.That(state, Is.False);
        Assert.That(home, Is.True);
    }
    [Test] public async Task CancelledTestStillRestoresWithIndependentToken()
    {
        using var cancelled = new CancellationTokenSource();
        int calls = 0;
        bool home = false;
        await using var session = await Open(new Fake());
        await Assert.ThrowsAsync<AggregateException>(() => session.VerifyBinaryControlAsync(_ => Task.FromResult(false), (_, token) =>
        {
            if (++calls == 1) { cancelled.Cancel(); throw new OperationCanceledException(); }
            Assert.That(token.IsCancellationRequested, Is.False);
            return Task.CompletedTask;
        }, _ => { home = true; return Task.CompletedTask; }, cancelled.Token));
        Assert.That(calls, Is.EqualTo(2));
        Assert.That(home, Is.True);
    }
    [Test] public async Task OriginalFailureAndRestorationFailureAreBothRetained()
    {
        int calls = 0;
        bool home = false;
        await using var session = await Open(new Fake());
        var error = await Assert.ThrowsAsync<AggregateException>(() => session.VerifyBinaryControlAsync(_ => Task.FromResult(false),
            (_, _) => Task.FromException(++calls == 1 ? new IOException("original") : new InvalidOperationException("restore")),
            _ => { home = true; return Task.CompletedTask; }));
        Assert.That(error!.InnerExceptions.Select(e => e.Message), Is.EqualTo(new[] { "original", "restore" }));
        Assert.That(home, Is.True);
        Assert.That(File.ReadAllText(Directory.GetFiles(root, "*-control-result.json").Single()), Does.Contain("\"Passed\":false"));
    }
    [Test] public async Task UiAgreementCannotHideIndependentStateMismatch()
    {
        await using var session = await Open(new Fake());
        var error = await Assert.ThrowsAsync<AggregateException>(() => session.VerifyBinaryControlAsync(_ => Task.FromResult(false), (_, _) => Task.CompletedTask, _ => Task.CompletedTask));
        Assert.That(error!.InnerExceptions.Single().Message, Does.Contain("disagrees"));
    }
    [Test] public async Task SessionCleanupIsIdempotent()
    {
        var transport = new Fake();
        var session = await Open(transport);
        await session.DisposeAsync(); await session.DisposeAsync();
        Assert.That(transport.Deletes, Is.EqualTo(1));
    }
    [Test] public async Task OpeningFailureDeletesCreatedSession()
    {
        var transport = new Fake { FailActivate = true };
        await Assert.ThrowsAsync<IOException>(async () => await Open(transport));
        Assert.That(transport.Deletes, Is.EqualTo(1));
    }
    [Test] public async Task ExistingEvidenceCannotBeOverwritten()
    {
        await using var session = await Open(new Fake());
        await Assert.ThrowsAsync<ArgumentException>(async () => await Open(new Fake()));
    }
    [Test] public async Task CleanupFailureIsReported()
    {
        var session = await Open(new Fake { FailDelete = true });
        await Assert.ThrowsAsync<IOException>(async () => await session.DisposeAsync());
        Assert.That(Directory.GetFiles(root, "*-session-cleanup-failed.json"), Has.Length.EqualTo(1));
    }
    private Task<MacTestSession> Open(Fake fake) => MacTestSession.OpenAsync(fake, root, Identity, _ => Task.CompletedTask);

    [TestCase(true, 1)]
    [TestCase(false, 3)]
    public async Task RoomsTabCanRestorePreviousDetailPage(bool requestedRoom, int clicks)
    {
        static string Node(string type, string id, string label = "", bool selected = false) =>
            $"<{type} identifier='{id}' label='{label}' selected='{selected.ToString().ToLowerInvariant()}' enabled='true' x='10' y='20' width='20' height='20'/>";
        var fake = new Fake();
        fake.Source = () => Window(fake.Clicks switch
        {
            0 => Node("XCUIElementTypeButton", "TabBar_tabBarItem_Home", selected:true) + Node("XCUIElementTypeButton", "TabBar_tabBarItem_Rooms"),
            2 when !requestedRoom => Node("XCUIElementTypeStaticText", "rooms_roomCardView_title", "Office"),
            _ => Node("XCUIElementTypeButton", "rooms_roomDetails_backButton") + Node("XCUIElementTypeStaticText", "rooms_roomDetails_roomNameLabel", requestedRoom || fake.Clicks == 3 ? "Office" : "Kitchen")
        });
        await using var session = await Open(fake);
        await new MacHomeNavigation(session).OpenRoomAsync("Office");
        Assert.That(fake.Clicks, Is.EqualTo(clicks));
    }

    internal sealed class Fake : IMacTransport
    {
        public int Clicks, Deletes;
        public int AppState = 4;
        public List<string> Requests { get; } = [];
        public List<string> ClickPayloads { get; } = [];
        public bool FailClick, FailActivate, FailDelete, ChangeAfterScreenshot, InvalidScreenshot;
        public Action? BeforeClick;
        public Func<string>? Source;
        private bool screenshot;
        public Task<JsonElement> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(path);
            object? value = null;
            if (path == "session") value = new { sessionId = "test-session" };
            else if (method == HttpMethod.Delete) { Deletes++; if (FailDelete) throw new IOException("delete"); }
            else if (path.EndsWith("execute/sync"))
            {
                var payload = JsonSerializer.SerializeToElement(body);
                if (payload.GetProperty("script").GetString() == "macos: click")
                {
                    BeforeClick?.Invoke(); Clicks++; ClickPayloads.Add(payload.GetRawText());
                    if (FailClick) throw new IOException("click");
                }
                else if (payload.GetProperty("script").GetString() == "macos: queryAppState") value = AppState;
                else if (FailActivate) throw new IOException("activate");
            }
            else if (path.EndsWith("/source")) value = Source?.Invoke() ?? Window(screenshot && ChangeAfterScreenshot ? "" : Button);
            else if (path.EndsWith("/screenshot")) { screenshot = true; value = Convert.ToBase64String(InvalidScreenshot ? new byte[] {0} : new byte[] {137,80,78,71,13,10,26,10,0}); }
            return Task.FromResult(JsonSerializer.SerializeToElement(value));
        }
    }

    [TestCase("http://192.0.2.1:4727/")][TestCase("http://user@localhost:4727/")]
    [TestCase("http://localhost:4727/path")][TestCase("http://localhost:4727/?query")]
    public void RemoteOrAmbiguousEndpointsAreRejected(string url) => Assert.Throws<ArgumentException>(() => new MacHttpTransport(new Uri(url)));
    [TestCase(500)][TestCase(302)]
    public async Task FailedHttpCommandsAreNotRetried(int status)
    {
        var handler = new Handler(status, "{\"value\":{\"message\":\"secret\"}}");
        using var transport = new MacHttpTransport(new Uri("http://127.0.0.1:4727"), handler);
        var error = await Assert.ThrowsAsync<IOException>(() => transport.SendAsync(HttpMethod.Post, "session/x/execute/sync", new { script = "macos: click", args = new[] { new { x = 20, y = 30 } } }, CancellationToken.None));
        Assert.That(handler.Calls, Is.EqualTo(1));
        Assert.That(error!.Message, Does.Not.Contain("secret"));
    }
    [Test] public async Task WebDriverErrorInSuccessfulHttpIsRejected()
    {
        using var transport = new MacHttpTransport(new Uri("http://127.0.0.1:4727"), new Handler(200, "{\"value\":{\"error\":\"unknown error\",\"message\":\"private\"}}"));
        await Assert.ThrowsAsync<IOException>(() => transport.SendAsync(HttpMethod.Post, "session", new {}, CancellationToken.None));
    }
    private sealed class Handler(int status, string body) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        { Calls++; return Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body) }); }
    }
}
