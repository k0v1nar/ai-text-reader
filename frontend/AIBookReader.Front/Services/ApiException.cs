namespace AIBookReader.Front.Services;

public sealed class ApiException : Exception
{
    public int StatusCode { get; }

    public ApiException(int statusCode, string body)
        : base($"Api {statusCode}: {body}")
    {
        StatusCode = statusCode;
    }
}