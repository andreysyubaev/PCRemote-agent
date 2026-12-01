using System.Net;
using System.Text;

namespace PCRemote.Tests.TestDoubles;

public sealed class TelegramApiErrorHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _statusCode;
    private readonly int _errorCode;
    private readonly string _description;

    public TelegramApiErrorHandler(
        int errorCode = 500,
        string description = "Simulated Telegram API error")
    {
        _errorCode = errorCode;
        _description = description;
        _statusCode = errorCode switch
        {
            401 => HttpStatusCode.Unauthorized,
            409 => HttpStatusCode.Conflict,
            429 => HttpStatusCode.TooManyRequests,
            _ => HttpStatusCode.InternalServerError
        };
    }

    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        RequestCount++;

        var responseBody = $$"""
                            {
                                "ok": false,
                                "error_code": {{_errorCode}},
                                "description": "{{_description}}"
                            }
                            """;

        return Task.FromResult(new HttpResponseMessage(_statusCode)
        {
            Content = new StringContent(
                responseBody,
                Encoding.UTF8,
                "application/json")
        });
    }
}
