using System.Collections.Immutable;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Sunmeat.Morph;

/// <summary>Diagnostic severity.</summary>
public enum MorphSeverity
{
    /// <summary>Mapping may still be possible.</summary>
    Warning,
    /// <summary>Mapping or configuration is invalid.</summary>
    Error
}

/// <summary>A sanitized diagnostic containing type and destination path metadata.</summary>
public sealed record MorphDiagnostic(string Code, string Path, string SourceType, string DestinationType, string Message,
    MorphSeverity Severity = MorphSeverity.Error);

/// <summary>Represents a mapping failure.</summary>
public sealed class MorphException : InvalidOperationException
{
    internal MorphException(MorphDiagnostic diagnostic) : base(diagnostic.Message) => Diagnostic = diagnostic;
    /// <summary>Failure details with a stable code.</summary>
    public MorphDiagnostic Diagnostic { get; }
}

/// <summary>An attempted mapping. Warnings or errors never retain source values.</summary>
public sealed class MorphResult<T>
{
    internal MorphResult(T? value, ImmutableArray<MorphDiagnostic> diagnostics, CultureInfo culture) =>
        (Value, Diagnostics, this.culture) = (value, diagnostics, culture);

    private readonly CultureInfo culture;
    /// <summary>The mapped value, if available.</summary>
    public T? Value { get; }
    /// <summary>Structured diagnostics.</summary>
    public ImmutableArray<MorphDiagnostic> Diagnostics { get; }
    /// <summary>Errors that prevented mapping.</summary>
    public IEnumerable<MorphDiagnostic> Errors => Diagnostics.Where(item => item.Severity == MorphSeverity.Error);
    /// <summary>Whether mapping completed.</summary>
    public bool IsSuccess => !Errors.Any();
    /// <summary>Renders a culture-aware result summary and diagnostic paths.</summary>
    public string ToText() => PlanReport.Render(Diagnostics, culture, IsSuccess);
    /// <summary>Serializes diagnostics without the mapped model.</summary>
    public string ToJson() => JsonSerializer.Serialize(new { IsSuccess, Diagnostics });
    /// <summary>Renders the result as a Markdown code block.</summary>
    public string ToMarkdown() => PlanReport.Markdown(ToText());
}

/// <summary>Describes one structural binding in a mapping plan.</summary>
public sealed record MorphBinding(string Destination, string? Source, string Strategy);

/// <summary>Describes a mapping without reading source values or invoking callbacks.</summary>
public sealed class MorphPlan
{
    internal MorphPlan(Type source, Type destination, string? constructor, IEnumerable<MorphBinding> bindings,
        IEnumerable<MorphDiagnostic> diagnostics, CultureInfo culture)
    {
        Source = source.FullName ?? source.Name;
        Destination = destination.FullName ?? destination.Name;
        Constructor = constructor;
        Bindings = [.. bindings];
        Diagnostics = [.. diagnostics];
        this.culture = culture;
    }
    private readonly CultureInfo culture;
    /// <summary>The source contract.</summary>
    public string Source { get; }
    /// <summary>The destination contract.</summary>
    public string Destination { get; }
    /// <summary>The selected constructor signature, if statically known.</summary>
    public string? Constructor { get; }
    /// <summary>Structural bindings and exclusions.</summary>
    public ImmutableArray<MorphBinding> Bindings { get; }
    /// <summary>Configuration problems and warnings.</summary>
    public ImmutableArray<MorphDiagnostic> Diagnostics { get; }
    /// <summary>True when the plan has no statically known errors.</summary>
    public bool IsValid => Diagnostics.All(item => item.Severity != MorphSeverity.Error);
    /// <summary>Throws if validation found a structural error.</summary>
    public void ThrowIfInvalid()
    {
        if (Diagnostics.FirstOrDefault(item => item.Severity == MorphSeverity.Error) is { } error)
            throw new MorphException(error);
    }
    /// <summary>Formats the structural plan as text.</summary>
    public string ToText()
    {
        var heading = culture.TwoLetterISOLanguageName == "uk" ? "План маппінгу" : "Mapping plan";
        var text = new StringBuilder(heading).AppendLine().Append(Source).Append(" → ").AppendLine(Destination);
        if (Constructor is not null)
            text.AppendLine(Constructor);
        foreach (var item in Bindings)
            text.Append(item.Source ?? "—").Append(" → ").Append(item.Destination).Append(" · ").AppendLine(item.Strategy);
        return text.Append(PlanReport.Render(Diagnostics, culture, IsValid)).ToString();
    }
    /// <summary>Serializes the plan and its diagnostics.</summary>
    public string ToJson() => JsonSerializer.Serialize(this);
    /// <summary>Renders the plan as a Markdown code block.</summary>
    public string ToMarkdown() => PlanReport.Markdown(ToText());
    /// <summary>Renders an offline HTML view with escaped plan text.</summary>
    public string ToHtml() => "<!doctype html><html lang=\"" +
        (culture.TwoLetterISOLanguageName == "uk" ? "uk" : "en") +
        "\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
        "<title>Sunmeat.Morph</title><style>body{color-scheme:light dark;font:16px system-ui;margin:2rem auto;padding:0 1rem;max-width:64rem}" +
        "pre{white-space:pre-wrap;overflow-wrap:anywhere;background:#263344;color:#e6f4ff;border-radius:1rem;padding:1.5rem}</style>" +
        "<main><h1>Sunmeat.Morph</h1><pre>" + WebUtility.HtmlEncode(ToText()) + "</pre></main></html>";
    /// <summary>Saves an offline HTML plan.</summary>
    public void SaveHtml(string path) => File.WriteAllText(path, ToHtml());
    /// <summary>Saves a structured JSON plan.</summary>
    public void SaveJson(string path) => File.WriteAllText(path, ToJson());
}

internal static class PlanReport
{
    public static string Render(IEnumerable<MorphDiagnostic> items, CultureInfo culture, bool success)
    {
        var uk = culture.TwoLetterISOLanguageName == "uk";
        var text = new StringBuilder(uk
            ? success ? "Перевірку пройдено" : "Перевірку не пройдено"
            : success ? "Validation passed" : "Validation failed");
        foreach (var item in items)
            text.AppendLine().Append('[').Append(Safe(item.Code)).Append("] ").Append(Safe(item.Path))
                .Append(" · ").Append(Safe(item.Message));
        return text.ToString();
    }
    public static string Markdown(string text) => "~~~text\n" + text.Replace("~~~", "~ ~ ~", StringComparison.Ordinal) + "\n~~~\n";
    private static string Safe(string text) => string.Concat(text.Select(c =>
        char.IsControl(c) || c is >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069' ? ' ' : c));
}

internal static class Problems
{
    public static MorphException Error(string code, string path, Type source, Type target, string message) =>
        new(Describe(code, path, source, target, message));

    public static MorphDiagnostic Describe(string code, string path, Type source, Type target, string message,
        MorphSeverity severity = MorphSeverity.Error) =>
        new(code, path, source.FullName ?? source.Name, target.FullName ?? target.Name, message, severity);
}
