using System.Net.Http.Json;
using System.Text.Json;

namespace IoTPlatform.Web.Api;

/// <summary>
/// What the UI shows when an API call fails. Built from the API's ProblemDetails
/// (title, status, detail, and the "errors" map of a validation 400), or from a network failure.
/// </summary>
public sealed record ApiProblem(
    int Status,
    string Title,
    string? Detail = null,
    IReadOnlyDictionary<string, string[]>? Errors = null,
    string? TraceId = null)
{
    public bool HasFieldErrors => Errors is { Count: > 0 };

    /// <summary>True for 5xx and for failures with no HTTP response at all (Status 0).</summary>
    public bool IsFault => Status is 0 or >= 500;

    internal static ApiProblem Unreachable() => new(
        0,
        "Can't reach the API",
        "Check that the API is running and that Api:BaseUrl points to it.");

    internal static ApiProblem TimedOut() => new(
        0,
        "The API took too long to respond",
        "Try again. If it keeps happening, check that the API is running.");

    internal static ApiProblem UnreadableResponse(int status) => new(
        status,
        "The API sent a response this app can't read",
        "The API and the web app may be out of step. Update both to the latest Development branch.");

    internal static async Task<ApiProblem> FromResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        var fallback = new ApiProblem(
            status,
            string.IsNullOrWhiteSpace(response.ReasonPhrase) ? $"Request failed with status {status}" : response.ReasonPhrase);

        try
        {
            var body = await response.Content.ReadFromJsonAsync<ProblemBody>(ApiClientBase.JsonOptions, cancellationToken);
            if (body is null)
            {
                return fallback;
            }

            return new ApiProblem(
                body.Status ?? status,
                string.IsNullOrWhiteSpace(body.Title) ? fallback.Title : body.Title,
                body.Detail,
                body.Errors,
                body.TraceId);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // Not JSON (for example an HTML error page from a proxy): show the status line instead.
            return fallback;
        }
    }

    private sealed record ProblemBody(int? Status, string? Title, string? Detail, Dictionary<string, string[]>? Errors, string? TraceId);
}