namespace IoTPlatform.Web.Api;

/// <summary>
/// Thrown by <see cref="ApiClientBase"/> for any failed call. Pages catch it and hand
/// <see cref="Problem"/> to <c>&lt;ApiErrorAlert&gt;</c>.
/// </summary>
public sealed class ApiException : Exception
{
    public ApiException(ApiProblem problem, Exception? innerException = null)
        : base(problem.Detail is null ? problem.Title : $"{problem.Title}: {problem.Detail}", innerException)
    {
        Problem = problem;
    }

    public ApiProblem Problem { get; }
}