

using Microsoft.Extensions.Logging;

namespace SomeDelegatingHandlerTests;

using SomeDelegatingHandler = SomeDelegatingHandler.SomeDelegatingHandler;

/// <summary>
/// A class derived from <see cref="SomeDelegatingHandler"/> to test execution.
/// </summary>
public class TestDelegatingHandler : SomeDelegatingHandler
{
    public bool Called = false;

    public TestDelegatingHandler(string name, ILogger logger) 
        : base(name, logger)
    {
    }

    public new HttpResponseMessage Send(HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        Called = true;
        return base.Send(httpRequestMessage, cancellationToken);
    }

    public new async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
    {
        Called = true;
        return await base.SendAsync(httpRequestMessage, cancellationToken);
    }

}

