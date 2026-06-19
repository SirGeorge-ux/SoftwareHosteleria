using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SoftwareHosteleria.Infrastructure.Persistence;
using StackExchange.Redis;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Services;

public class RedisDiagnosticCacheBufferTests
{
    private readonly IConnectionMultiplexer _redisMock;
    private readonly IDatabase _dbMock;
    private readonly RedisDiagnosticCache _cache;

    public RedisDiagnosticCacheBufferTests()
    {
        _redisMock = Substitute.For<IConnectionMultiplexer>();
        _dbMock = Substitute.For<IDatabase>();
        _redisMock.GetDatabase().Returns(_dbMock);

        _cache = new RedisDiagnosticCache(_redisMock);
    }

    [Fact]
    public async Task PushMetric_WhenRedisAvailable_WritesDirectly()
    {
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>())
            .Returns(1);

        await _cache.PushMetricAsync("tenant-1", "EVT:7A:test");

        await _dbMock.Received(1).ListRightPushAsync(
            (RedisKey)"metrics:tenant-1",
            Arg.Any<RedisValue>());
    }

    [Fact]
    public async Task PushMetric_WhenRedisThrows_DoesNotLoseMetric()
    {
        // First call: Redis throws
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>())
            .ThrowsAsync(new RedisException("Connection refused"));

        await _cache.PushMetricAsync("tenant-1", "EVT:7A:test");

        // First call should have attempted Redis
        await _dbMock.Received(1).ListRightPushAsync(
            (RedisKey)"metrics:tenant-1",
            Arg.Any<RedisValue>());

        // Clear received calls and make Redis available again
        _dbMock.ClearReceivedCalls();
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>())
            .Returns(1);

        // Second call: should drain buffer AND write current metric
        await _cache.PushMetricAsync("tenant-1", "EVT:7F:test");

        // Should have flushed the buffered EVT:7A AND written the new EVT:7F
        await _dbMock.Received(2).ListRightPushAsync(
            (RedisKey)"metrics:tenant-1",
            Arg.Any<RedisValue>());
    }

    [Fact]
    public async Task PushMetric_WhenRedisStaysUnavailable_DoesNotCrash()
    {
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>())
            .ThrowsAsync(new RedisException("Connection refused"));

        // Should not throw — metric is buffered silently
        var act = () => _cache.PushMetricAsync("tenant-1", "EVT:7A:test");
        await act.Should().NotThrowAsync();

        // Multiple calls should also not crash
        await act.Should().NotThrowAsync();
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task PushMetric_WhenRedisTimeout_BuffersMetric()
    {
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>())
            .ThrowsAsync(new RedisTimeoutException("Timeout"));

        await _cache.PushMetricAsync("tenant-1", "EVT:7A:timeout-test");

        // Should not throw
        // Next successful call should drain + write
        _dbMock.ClearReceivedCalls();
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>()).Returns(1);

        await _cache.PushMetricAsync("tenant-1", "EVT:7F:timeout-test");

        await _dbMock.Received(2).ListRightPushAsync(
            (RedisKey)"metrics:tenant-1", Arg.Any<RedisValue>());
    }

    [Fact]
    public async Task PushMetric_BufferDoesNotDrain_WhenRedisStaysDown()
    {
        // Fill buffer with 2 failed metrics
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>())
            .ThrowsAsync(new RedisException("Connection refused"));
        await _cache.PushMetricAsync("tenant-1", "EVT:7A:1");
        await _cache.PushMetricAsync("tenant-1", "EVT:7A:2");

        // Third call also fails — buffer should NOT drain (re-enqueue + stop)
        _dbMock.ClearReceivedCalls();
        await _cache.PushMetricAsync("tenant-1", "EVT:7A:3");

        // Verify it tried to drain but failed
        await _dbMock.Received(1).ListRightPushAsync(
            (RedisKey)"metrics:tenant-1", Arg.Any<RedisValue>());
        // Only the first buffered item was attempted, then it stopped
    }

    [Fact]
    public async Task PushMetric_NonRedisException_Propagates()
    {
        _dbMock.ListRightPushAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>())
            .ThrowsAsync(new ArgumentException("Invalid key"));

        var act = () => _cache.PushMetricAsync("tenant-1", "EVT:7A:test");
        await act.Should().ThrowAsync<ArgumentException>();
    }
}
