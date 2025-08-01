

namespace SomeDelegatingHandlerTests;

/// <remarks>
/// This class can be used to simulate a success scenario when constructed with <see cref="DelegatingHandlerStub(HttpResponseMessage)" />,
/// or an exception scenario when constructed with <see cref="DelegatingHandlerStub(Exception)" />.
/// </remarks>
public class DelegatingHandlerStub : DelegatingHandler
{
    /// <summary>
    /// The <see cref="Exception" /> to be thrown by the <see cref="DelegatingHandlerStub" /> when either
    /// <see cref="Send" /> or <see cref="SendAsync" /> is called.
    /// </summary>
    private readonly Exception? _exception;

    /// <summary>
    /// The <see cref="HttpResponseMessage" /> to be returned by the <see cref="DelegatingHandlerStub" /> when either
    /// <see cref="Send" /> or <see cref="SendAsync" /> is called.
    /// </summary>
    private readonly HttpResponseMessage? _response;

    /// <summary>
    /// Initializes a new instance of the <see cref="DelegatingHandlerStub" /> class with the specified <see cref="HttpResponseMessage" />.
    /// </summary>
    /// <param name="response">
    /// <inheritdoc cref="_response" path="/summary" />
    /// </param>
    public DelegatingHandlerStub(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response, nameof(response));

        _response = response;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DelegatingHandlerStub" /> class with the specified <see cref="Exception" />.
    /// </summary>
    /// <param name="exception">
    /// <inheritdoc cref="_exception" path="/summary" />
    /// </param>
    public DelegatingHandlerStub(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception, nameof(exception));

        _exception = exception;
    }

    /// <summary>
    /// Simulates throwing the <see cref="Exception" /> or receiving the <see cref="HttpResponseMessage" /> specified in
    /// the constructor when the <see cref="DelegatingHandlerStub" /> is invoked.
    /// </summary>
    /// <param name="request">The <see cref="HttpRequestMessage" /> that would be sent, which is ignored.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> to cancel operation, which is ignored.</param>
    /// <returns>
    /// The <see cref="HttpResponseMessage" /> that was specified in the the <see cref="DelegatingHandlerStub(HttpResponseMessage)" />
    /// constructor.
    /// </returns>
    /// <exception cref="Exception">
    /// The <see cref="Exception" /> that was specified in the <see cref="DelegatingHandlerStub(Exception)" />
    /// constructor.
    /// </exception>
    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return _exception != null ? throw _exception : _response!;
    }

    /// <inheritdoc cref="Send(HttpRequestMessage, CancellationToken)" />
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return _exception != null ? throw _exception : Task.FromResult(_response!);
    }
}


