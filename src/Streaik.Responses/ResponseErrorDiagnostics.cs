using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Streaik.Responses;

/// <summary>A non-success Responses HTTP reply with an optional, sanitized diagnostic.</summary>
public sealed class ResponsesHttpException : HttpRequestException
{
    internal ResponsesHttpException(HttpStatusCode status, string? diagnostic)
        : base("The Responses endpoint rejected the request.", null, status) => Diagnostic = diagnostic;

    public string? Diagnostic { get; }
}

/// <summary>Filters structured upstream diagnostics before they can be displayed to callers.</summary>
public static partial class ResponseErrorDiagnostics
{
    private const int MaxBodyBytes = 16 * 1024;

    internal static async Task<byte[]?> ReadBodyAsync(HttpContent content, CancellationToken ct)
    {
        if (content.Headers.ContentLength > MaxBodyBytes) return null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            await using var stream = await content.ReadAsStreamAsync(deadline.Token);
            var bytes = new byte[MaxBodyBytes + 1];
            var count = await stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, deadline.Token);
            return count > MaxBodyBytes ? null : bytes[..count];
        }
        catch (Exception error) when (!ct.IsCancellationRequested && error is IOException or HttpRequestException or OperationCanceledException)
        {
            return null;
        }
    }

    public static bool IsCredentialHeader(string name) => name.Equals("Authorization", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Proxy-Authorization", StringComparison.OrdinalIgnoreCase) || name.Equals("Cookie", StringComparison.OrdinalIgnoreCase)
        || name.EndsWith("-key", StringComparison.OrdinalIgnoreCase) || name.EndsWith("-token", StringComparison.OrdinalIgnoreCase)
        || name.EndsWith("-secret", StringComparison.OrdinalIgnoreCase) || name.EndsWith("-authorization", StringComparison.OrdinalIgnoreCase)
        || name.EndsWith("-cookie", StringComparison.OrdinalIgnoreCase) || name.Equals("api_key", StringComparison.OrdinalIgnoreCase);

    public static IEnumerable<string> CredentialValues(string header)
    {
        yield return header;
        // Authorization includes a scheme; providers often echo just the value.
        var separator = header.IndexOf(' ');
        if (separator > 0) yield return header[(separator + 1)..].Trim();
        foreach (var part in header.Split(';'))
        {
            var equals = part.IndexOf('=');
            if (equals >= 0 && equals < part.Length - 1) yield return part[(equals + 1)..].Trim();
        }
    }

    public static string? Sanitize(string? message, IEnumerable<string> credentials)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 2048
            || message.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t'))
            || TraceOrMarkup().IsMatch(message)) return null;

        foreach (var value in credentials.Distinct(StringComparer.Ordinal).OrderByDescending(value => value.Length))
        {
            if (string.IsNullOrWhiteSpace(value)) continue;
            message = value.Length < 8
                ? Regex.Replace(message, $@"(?<![\w-]){Regex.Escape(value)}(?![\w-])", "[redacted]", RegexOptions.CultureInvariant)
                : message.Replace(value, "[redacted]", StringComparison.Ordinal);
        }
        message = Token().Replace(message, "[redacted]");
        return message.Length <= 2048 ? message : null;
    }

    [GeneratedRegex(@"<!doctype\s|<html(?:\s|>)|stack\s*trace|traceback \(most recent call last\)|(?:\r?\n)\s*at\s+[^\r\n]+\(", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TraceOrMarkup();

    [GeneratedRegex(@"\bsk-[A-Za-z0-9_*\-]{8,}|\bBearer\s+[A-Za-z0-9_./+\-]{12,}=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Token();
}
