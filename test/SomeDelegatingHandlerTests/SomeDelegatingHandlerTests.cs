
using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using FakeItEasy;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace SomeDelegatingHandlerTests;

using SomeDelegatingHandler = SomeDelegatingHandler.SomeDelegatingHandler;

[TestClass]
public sealed class SomeDelegatingHandlerTests
{
    private readonly FakeLogger _logger = new FakeLogger();
    //private readonly ILogger _logger = A.Fake<ILogger<TestDelegatingHandler>>();
    private readonly HttpRequestMessage _request = new(HttpMethod.Get, new Uri("https://defcon.org/"));
    private TestDelegatingHandler _handler;  // Inherits from SomeDelegatingHandler.

    [ClassInitialize]
    public static void ClassInit(TestContext context)
    {
    }

    [TestInitialize]
    public void Initialize()
    {
        _handler = new TestDelegatingHandler("🚀", _logger);
    }

    #region Constructors

    [TestMethod]
    public void Constructor_ValidArguments_Constructed()
    {
        // Arrange
        string name = "DelegatingHandlerA";

        // Act
        var someDelegatingHandler = new SomeDelegatingHandler(name, _logger);

        // Assert
        someDelegatingHandler.Should().NotBeNull();
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("\t")]
    [DataRow("\n")]
    public void Constructor_InvalidName_ThrowsArgumentException(string name)
    {
        // Arrange
        // Act
        Action act = () => new SomeDelegatingHandler(name, _logger);

        act.Should().Throw<ArgumentException>().And.ParamName.Should().Be(nameof(name));
    }

    [TestMethod]
    public void Constructor_NullLogger_ThrowsNullArgumentException()
    {
        // Arrange
        string name = "DelegatingHandlerA";
        ILogger logger = null!;

        // Act
        Action act = () => new SomeDelegatingHandler(name, logger);

        act.Should().Throw<ArgumentNullException>().And.ParamName.Should().Be(nameof(logger));
    }


    #endregion Constructors


    [TestMethod]
    public void Send_ValidHttpRequestMessage_ThrowsNotImplementedException()
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(HttpStatusCode.Accepted)
        {
            RequestMessage = _request,
        };
        var innerHandler = new DelegatingHandlerStub(responseMessage);

        _handler.InnerHandler = innerHandler;

        // Act
        Action act = () => _handler.Send(_request, CancellationToken.None);

        //Assert
        act.Should().Throw<NotImplementedException>();
        _handler.Called.Should().BeTrue();
    }

    [TestMethod]
    public async Task SendAsync_ValidHttpRequestMessage_ReturnsHttpResponse()
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = _request,
        };
        
        var innerHandler = new DelegatingHandlerStub(responseMessage);
        _handler.InnerHandler = innerHandler;

        // Act
        HttpResponseMessage response = await _handler.SendAsync(_request
            , new CancellationToken());

        // Assert
        response.Should().Be(responseMessage);
        _handler.Called.Should().BeTrue();
    }

    [TestMethod]
    public async Task SendAsync_ThrowsException_ThrowsHttpRequestException()
    {
        // Arrange
         var innerHandler = new DelegatingHandlerStub(new HttpRequestException());
        _handler.InnerHandler = innerHandler;

        // Act
        Func<Task<HttpResponseMessage>> act = async () =>
            await _handler.SendAsync(_request, new CancellationToken());

        // Assert
        await act.Should().ThrowAsync<HttpRequestException>();
        _handler.Called.Should().BeTrue();

        //A.CallTo(() => _logger.LogError(A<HttpRequestException>._, SomeDelegatingHandler.SomeExceptionOccurred))
        //    .MustHaveHappenedOnceExactly();

        var r = _logger.LatestRecord;
        r.Level.Should().Be(LogLevel.Error);
        r.Exception.Should().BeOfType<HttpRequestException>();
        r.Message.Should().Be(SomeDelegatingHandler.SomeExceptionOccurred);
    }

    [TestMethod]
    public async Task SendAsync_FromHttpClientFactory_ReturnsHttpResponse()
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = _request,
        };

        var services = new ServiceCollection();

        // Registering with ServiceCollection to set and preserve instance lifetime.
        services.AddKeyedTransient(typeof(TestDelegatingHandler), "A", (sp,_) => new TestDelegatingHandler("A", _logger))
                .AddKeyedTransient(typeof(TestDelegatingHandler), "B", (sp,_) => new TestDelegatingHandler("B", _logger))
                .AddTransient(sp => new DelegatingHandlerStub(responseMessage));

        services.AddHttpClient("🚀")  // Could ConfigurePrimaryHttpMessageHandler
            .AddHttpMessageHandler(sp => sp.GetRequiredKeyedService<TestDelegatingHandler>("A"))
            .AddHttpMessageHandler(sp => sp.GetRequiredKeyedService<TestDelegatingHandler>("B"))
            .AddHttpMessageHandler(sp => sp.GetRequiredService<DelegatingHandlerStub>());

        // If just test code we could just pass in a delegate/function, but stay close to
        // expected production usage.
        // .AddHttpMessageHandler(sp => new TestDelegatingHandler("A", _logger)

        var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpClientFactory>();
        var client = factory.CreateClient("🚀");

        // Act
        var response = await client.SendAsync(_request);

        // Assert
        response.Should().Be(responseMessage);
        
        var snapshot = _logger.Collector.GetSnapshot();
        snapshot.Count.Should().Be(4);
        snapshot.All(r => r.Level == LogLevel.Debug).Should().BeTrue();
        snapshot[0].Message.Should().Contain("A").And.Contain("Start").And
            .Contain(nameof(SomeDelegatingHandler)).And.Contain("SendAsync");
        snapshot[1].Message.Should().Contain("B").And.Contain("Start").And
            .Contain(nameof(SomeDelegatingHandler)).And.Contain("SendAsync");
        snapshot[2].Message.Should().Contain("B").And.Contain("End").And
            .Contain(nameof(SomeDelegatingHandler)).And.Contain("SendAsync");
        snapshot[3].Message.Should().Contain("A").And.Contain("End").And
            .Contain(nameof(SomeDelegatingHandler)).And.Contain("SendAsync");


        var handler = GetHandlerFromHttpClient(client);  // Get creative and use reflection to obtain internal properties.
        List<DelegatingHandler> handlers = GetDelegatingHandlerChain(handler);
        
        handlers.Should().HaveCount(6);
        handlers.Where(h => h.GetType() == typeof(TestDelegatingHandler)).Should().HaveCount(2);
        handlers.Where(h => h.GetType() == typeof(DelegatingHandlerStub)).Should().HaveCount(1);

        ((TestDelegatingHandler)handlers[2]).Name.Should().Be("A");
        ((TestDelegatingHandler)handlers[3]).Name.Should().Be("B");

        handlers[4].Should().BeOfType<DelegatingHandlerStub>();
    }


    private static HttpMessageHandler GetHandlerFromHttpClient(HttpClient client)
    {
        var handlerField = typeof(HttpMessageInvoker)
            .GetField("_handler", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? typeof(HttpMessageInvoker)
            .GetField("handler", BindingFlags.NonPublic | BindingFlags.Instance); // fallback for .NET 5+

        return (HttpMessageHandler)handlerField!.GetValue(client)!;
    }

    private static List<DelegatingHandler> GetDelegatingHandlerChain(HttpMessageHandler handler)
    {
        var list = new List<DelegatingHandler>();
        while (handler is DelegatingHandler delegating)
        {
            list.Add(delegating);
            handler = delegating.InnerHandler;
        }
        return list;
    }

}
