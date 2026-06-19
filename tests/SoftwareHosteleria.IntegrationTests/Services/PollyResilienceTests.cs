using FluentAssertions;
using Polly;
using Polly.Extensions.Http;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Services;

/// <summary>
/// Tests for Polly resilience policies that wrap the EncryptionService HTTP client.
/// Policies are defined in Infrastructure/DependencyInjection.cs (GetRetryPolicy, GetCircuitBreakerPolicy).
/// 
/// NOTE: Circuit breaker test that requires the 30s break duration is excluded —
/// it would make CI too slow. Run circuit breaker scenarios manually or via a long-running test suite.
/// </summary>
public class PollyResilienceTests
{
    // Recreate the exact same policies from DependencyInjection
    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(3,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task RetryPolicy_SucceedsOnThirdAttempt_AfterTwoFailures()
    {
        int callCount = 0;
        var handler = new TestHandler(async (request, ct) =>
        {
            callCount++;
            if (callCount < 3)
                return new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{\"Result\":\"encrypted\"}")
            };
        });

        var client = new HttpClient(handler);
        var policy = GetRetryPolicy();

        var response = await policy.ExecuteAsync(() => client.GetAsync("http://test/encrypt"));

        callCount.Should().Be(3);
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    [Fact]
    public async Task RetryPolicy_ExhaustedRetries_ReturnsLastError()
    {
        var handler = new TestHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)));

        var client = new HttpClient(handler);
        var policy = GetRetryPolicy();

        var response = await policy.ExecuteAsync(() => client.GetAsync("http://test/encrypt"));

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task BusinessError_NotRetried()
    {
        int callCount = 0;
        var handler = new TestHandler((_, _) =>
        {
            callCount++;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{\"Error\":\"Invalid key\"}")
            });
        });

        var client = new HttpClient(handler);
        var policy = GetRetryPolicy();

        var response = await policy.ExecuteAsync(() => client.GetAsync("http://test/encrypt"));

        callCount.Should().Be(1); // NOT retried — 200 OK is not transient
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    private class TestHandler : DelegatingHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;
        public TestHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _handler(request, cancellationToken);
    }
}
