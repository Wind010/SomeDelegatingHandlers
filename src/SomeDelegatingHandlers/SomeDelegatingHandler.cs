
using Microsoft.Extensions.Logging;

namespace SomeDelegatingHandler;

/// <summary>
/// A custom delegating handler.
/// </summary>
public class SomeDelegatingHandler : DelegatingHandler
{
    private readonly ILogger _logger;

    public const string SomeExceptionOccurred = "Some exception occurred";

    public readonly string Name;

    public SomeDelegatingHandler(string name, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(null, nameof(name));
        }

        Name = name;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Sends an <see cref="HttpRequestMessage" /> to the inner handler to send to the server, tracking telemetry after the request is sent.
    /// </summary>
    /// <param name="httpRequestMessage">The <see cref="HttpRequestMessage" /> to send to the server.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> which can be used to cancel the operation.</param>
    /// <returns>A <see cref="HttpResponseMessage" /> that represents the response from the server.</returns>
    protected override HttpResponseMessage Send(HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Sends an <see cref="HttpRequestMessage" /> to the inner handler to send to the server as an asynchronous operation, tracking telemetry after the request is sent.
    /// </summary>
    /// <param name="httpRequestMessage">The <see cref="HttpRequestMessage" /> to send to the server.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> which can be used to cancel the operation.</param>
    /// <returns>A <see cref="Task{TResult}" /> that represents the asynchronous operation. The task result contains the <see cref="HttpResponseMessage" /> sent by the server.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
    {
        HttpResponseMessage result;

        try
        {
            _logger.LogDebug($"Start {Name}.{nameof(SomeDelegatingHandler)}.{nameof(SendAsync)}");

            result = await base.SendAsync(httpRequestMessage, cancellationToken);

            _logger.LogDebug($"End {Name}.{nameof(SomeDelegatingHandler)}.{nameof(SendAsync)}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, SomeExceptionOccurred);
            throw;
        }

        return result;
    }
}



