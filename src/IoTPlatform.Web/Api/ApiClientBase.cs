using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IoTPlatform.Web.Api;

/// <summary>
/// Base class for every API client in the web app (Phase 2: one per member, for example DeviceApiClient).
/// It handles JSON (enums travel as strings, like the API), and turns every failure into an
/// <see cref="ApiException"/> carrying an <see cref="ApiProblem"/>, so pages never parse errors themselves.
/// Use relative URLs such as "api/devices": the base address comes from Api:BaseUrl.
/// </summary>
public abstract class ApiClientBase
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;

    protected ApiClientBase(HttpClient http)
    {
        _http = http;
    }

    protected async Task<T> GetAsync<T>(string url, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Get, url, null, cancellationToken);
        return await ReadBodyAsync<T>(response, cancellationToken);
    }

    protected async Task<string> GetStringAsync(string url, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Get, url, null, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    protected async Task<TResponse> PostAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Post, url, body, cancellationToken);
        return await ReadBodyAsync<TResponse>(response, cancellationToken);
    }

    protected async Task PostAsync<TRequest>(string url, TRequest body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Post, url, body, cancellationToken);
    }

    protected async Task<TResponse> PutAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Put, url, body, cancellationToken);
        return await ReadBodyAsync<TResponse>(response, cancellationToken);
    }

    protected async Task PutAsync<TRequest>(string url, TRequest body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Put, url, body, cancellationToken);
    }

    protected async Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Delete, url, null, cancellationToken);
    }

    /// <summary>
    /// Sends one request. Returns only a success response; any other outcome throws <see cref="ApiException"/>.
    /// Use it directly for calls the helpers above do not cover (for example a POST with no body).
    /// The caller disposes the response.
    /// </summary>
    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            using var request = new HttpRequestMessage(method, url.TrimStart('/'));
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);
            }

            response = await _http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(ApiProblem.Unreachable(), ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient.Timeout elapsed. A caller-requested cancellation is left to propagate.
            throw new ApiException(ApiProblem.TimedOut(), ex);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            throw new ApiException(await ApiProblem.FromResponseAsync(response, cancellationToken));
        }
    }

    private static async Task<T> ReadBodyAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            if (value is not null)
            {
                return value;
            }
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new ApiException(ApiProblem.UnreadableResponse((int)response.StatusCode), ex);
        }

        throw new ApiException(ApiProblem.UnreadableResponse((int)response.StatusCode));
    }
}