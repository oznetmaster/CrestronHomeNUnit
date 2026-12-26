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
    public string XPath
    {
        get
        {
            if (!ElementType.StartsWith("XCUIElementType", StringComparison.Ordinal) || !ElementType.All(char.IsAsciiLetter))
                throw new ArgumentException("Use an XCTest element type.");
            if (Identifier == null || (Identifier.Length == 0 && Label == null)) throw new ArgumentException("An accessibility identifier or explicit literal label is required.");
            return $"//XCUIElementTypeWindow[@identifier='SceneWindow']//{ElementType}[@identifier={Literal(Identifier)}" +
                (Label == null ? "]" : $" and @label={Literal(Label)}]");
        }
    }
    private static string Literal(string value) => !value.Contains('\'') ? $"'{value}'" : !value.Contains('"') ? $"\"{value}\"" :
        "concat(" + string.Join(",\"'\",", value.Split('\'').Select(part => $"'{part}'")) + ")";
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

    internal MacClickTarget RequireClickTarget(MacSelector selector)
    {
        var element = RequireElement(selector);
        var bounds = ReadBounds(element);
        var window = element.Ancestors("XCUIElementTypeWindow").Single(e => (string?)e.Attribute("identifier") == "SceneWindow");
        var windowBounds = ReadBounds(window);
        double x = bounds.X + bounds.Width / 2;
        double y = bounds.Y + bounds.Height / 2;
        if (!bounds.Contains(x, y) || !windowBounds.Contains(x, y))
            throw new InvalidOperationException("Mac UI control center is outside its visible SceneWindow.");
        return new MacClickTarget(bounds, x, y);
    }

    public bool Contains(MacSelector selector)
    {
        try { Require(selector); return true; }
        catch (InvalidOperationException) { return false; }
    }
    private XElement RequireElement(MacSelector selector)
    {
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
