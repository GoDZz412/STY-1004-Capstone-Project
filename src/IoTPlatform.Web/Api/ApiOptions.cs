using System.ComponentModel.DataAnnotations;

namespace IoTPlatform.Web.Api;

/// <summary>Bound to the "Api" section. Docker sets it with <c>Api__BaseUrl</c> (CONTRACT: Api:BaseUrl).</summary>
public sealed class ApiOptions
{
    public const string SectionName = "Api";

    [Required, Url]
    public string BaseUrl { get; set; } = string.Empty;

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 30;
}