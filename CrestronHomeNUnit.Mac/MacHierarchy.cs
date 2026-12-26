// Copyright (c) 2026 Neil Colvin. MIT licensed.
using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace CrestronHomeNUnit.Mac;

/// <summary>Literal accessibility selector, restricted to the active SceneWindow.
/// Labels are escaped as XPath literals, never executable XPath.</summary>
public sealed record MacSelector(string ElementType, string Identifier, string? Label = null)
{
    /// <summary>Restricts selection to a reviewed ancestor containing exactly one identifying descendant.</summary>
    public MacSelectorScope? Scope { get; init; }

    public string XPath
    {
        get
        {
            const string window = "//XCUIElementTypeWindow[@identifier='SceneWindow']";
            if (Scope == null) return window + "//" + Segment;
            return window + "//" + Scope.PathSegment + "//" + Segment;
        }
    }

    internal string Segment
    {
        get
        {
            if (!ElementType.StartsWith("XCUIElementType", StringComparison.Ordinal) || !ElementType.All(char.IsAsciiLetter))
                throw new ArgumentException("Use an XCTest element type.");
            if (Identifier == null || (Identifier.Length == 0 && Label == null)) throw new ArgumentException("An accessibility identifier or explicit literal label is required.");
            return $"{ElementType}[@identifier={Literal(Identifier)}" +
                (Label == null ? "]" : $" and @label={Literal(Label)}]");
        }
    }

    private static string Literal(string value) => !value.Contains('\'') ? $"'{value}'" : !value.Contains('"') ? $"\"{value}\"" :
        "concat(" + string.Join(",\"'\",", value.Split('\'').Select(part => $"'{part}'")) + ")";
}

/// <summary>A literal ancestor and a distinguishing descendant within it, for repeated UI rows.
/// Specify the observed marker depth when repeated anonymous ancestor containers would otherwise match.</summary>
public sealed record MacSelectorScope(MacSelector Ancestor, MacSelector Marker, int? MarkerDepth = null)
{
    internal string PathSegment
    {
        get
        {
            ArgumentNullException.ThrowIfNull(Ancestor);
            ArgumentNullException.ThrowIfNull(Marker);
            if (Ancestor.Scope != null || Marker.Scope != null)
                throw new ArgumentException("Nested selector scopes are not supported.");
            if (MarkerDepth is < 1 or > 16)
                throw new ArgumentOutOfRangeException(nameof(MarkerDepth));
            string path = MarkerDepth is int depth
                ? "./" + string.Concat(Enumerable.Repeat("*/", depth - 1))
                : ".//";
            return Ancestor.Segment + "[count(" + path + Marker.Segment + ")=1]";
        }
    }
}

public sealed record MacElement(string Identifier, string Label, string Value, bool Selected);

internal readonly record struct MacBounds(double X, double Y, double Width, double Height)
{
    internal bool Contains(double x, double y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}

internal readonly record struct MacClickTarget(MacBounds Bounds, double X, double Y);

/// <summary>Validated snapshot. Hidden duplicate Dialog trees are deliberately excluded.</summary>
public sealed class MacHierarchy
{
    private readonly XDocument document;
    public string Xml { get; }
    public MacHierarchy(string xml)
    {
        if (xml.Length > 4 * 1024 * 1024) throw new InvalidDataException("UI hierarchy exceeds 4 MiB.");
        using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4 * 1024 * 1024 });
        document = XDocument.Load(reader);
        if (document.Descendants("XCUIElementTypeWindow").Count(e => (string?)e.Attribute("identifier") == "SceneWindow") != 1)
            throw new InvalidDataException("Expected exactly one Crestron Home SceneWindow.");
        Xml = xml;
    }

    public MacElement Require(MacSelector selector)
    {
        var e = RequireElement(selector);
        return new MacElement((string?)e.Attribute("identifier") ?? "", (string?)e.Attribute("label") ?? "",
            (string?)e.Attribute("value") ?? "", (string?)e.Attribute("selected") == "true");
    }

    internal MacClickTarget RequireClickTarget(MacSelector selector) =>
        RequireClickTarget(selector, bounds => (bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));

    internal MacClickTarget RequireSliderTarget(MacSliderTrack track, double fraction) =>
        RequireClickTarget(track.Selector, bounds => track.Point(bounds, fraction));

    private MacClickTarget RequireClickTarget(MacSelector selector, Func<MacBounds, (double X, double Y)> point)
    {
        var element = RequireElement(selector);
        var bounds = ReadBounds(element);
        var window = element.Ancestors("XCUIElementTypeWindow").Single(e => (string?)e.Attribute("identifier") == "SceneWindow");
        var windowBounds = ReadBounds(window);
        var (x, y) = point(bounds);
        if (!bounds.Contains(x, y) || !windowBounds.Contains(x, y))
            throw new InvalidOperationException("Mac UI input point is outside its visible SceneWindow.");
        return new MacClickTarget(bounds, x, y);
    }

    public bool Contains(MacSelector selector)
    {
        try { Require(selector); return true; }
        catch (InvalidOperationException) { return false; }
    }
    private XElement RequireElement(MacSelector selector)
    {
        if (selector.Scope != null &&
            document.XPathSelectElements("//XCUIElementTypeWindow[@identifier='SceneWindow']//" + selector.Scope.PathSegment).Count() != 1)
            throw new InvalidOperationException("Expected one unambiguous Mac UI ancestor.");
        var matches = document.XPathSelectElements(selector.XPath).ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("Expected one unambiguous Mac UI control.");
        var e = matches[0];
        if ((string?)e.Attribute("enabled") != "true" || (string?)e.Attribute("visible") == "false" ||
            !Positive(e, "width") || !Positive(e, "height"))
            throw new InvalidOperationException("Mac UI control is disabled or not visible.");
        return e;
    }

    private static MacBounds ReadBounds(XElement e)
    {
        if (!Finite(e, "x", out double x) || !Finite(e, "y", out double y) ||
            !Finite(e, "width", out double width) || !Finite(e, "height", out double height) ||
            width <= 0 || height <= 0 || !double.IsFinite(x + width) || !double.IsFinite(y + height))
            throw new InvalidOperationException("Mac UI bounds must be a finite positive rectangle.");
        return new MacBounds(x, y, width, height);
    }

    private static bool Positive(XElement e, string attribute) => Finite(e, attribute, out var value) && value > 0;

    private static bool Finite(XElement e, string attribute, out double value) => double.TryParse((string?)e.Attribute(attribute),
        NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
}
