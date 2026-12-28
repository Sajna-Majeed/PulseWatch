using Microsoft.Data.SqlClient;
using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Domain.Entities;

namespace PulseWatch.IntegrationTests.Persistence;

public sealed class PersistenceTests : IClassFixture<PersistenceFixture>
{
    private readonly PersistenceFixture _fixture;

    public PersistenceTests(PersistenceFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task EndpointRepository_InsertsAndReadsEndpoint()
    {
        var repository = _fixture.GetRequiredService<IMonitoredEndpointRepository>();
        var endpoint = CreateEndpoint();

        await repository.InsertAsync(endpoint);
        var loaded = await repository.GetByIdAsync(endpoint.Id);

        Assert.NotNull(loaded);
        Assert.Equal(endpoint.Name, loaded.Name);
        Assert.Equal(endpoint.BaseUrl, loaded.BaseUrl);
        Assert.True(loaded.IsActive);

        await repository.DeleteAsync(endpoint.Id);
    }

    [Fact]
    public async Task MetricBucketRepository_InsertIfMissing_IsIdempotent()
    {
        var endpoints = _fixture.GetRequiredService<IMonitoredEndpointRepository>();
        var buckets = _fixture.GetRequiredService<IMetricBucketRepository>();
        var endpoint = CreateEndpoint();
        var bucketTime = TruncateToMinute(DateTime.UtcNow);
        var bucket = CreateBucket(endpoint.Id, bucketTime);

        await endpoints.InsertAsync(endpoint);

        Assert.True(await buckets.InsertIfMissingAsync(bucket));
        Assert.False(await buckets.InsertIfMissingAsync(bucket));
        Assert.NotNull(await buckets.GetAsync(endpoint.Id, bucketTime));

        await CleanupEndpointAsync(endpoint.Id);
    }

    [Fact]
    public async Task MetricBucketRepository_RejectsDuplicateMinuteBucket()
    {
        var endpoints = _fixture.GetRequiredService<IMonitoredEndpointRepository>();
        var buckets = _fixture.GetRequiredService<IMetricBucketRepository>();
        var endpoint = CreateEndpoint();
        var bucketTime = TruncateToMinute(DateTime.UtcNow);

        await endpoints.InsertAsync(endpoint);
        await buckets.InsertAsync(CreateBucket(endpoint.Id, bucketTime));

        var duplicate = CreateBucket(endpoint.Id, bucketTime);
        var exception = await Assert.ThrowsAsync<SqlException>(() => buckets.InsertAsync(duplicate));
        Assert.Contains("UQ_MetricBucket_Endpoint_BucketTime", exception.Message, StringComparison.OrdinalIgnoreCase);

        await CleanupEndpointAsync(endpoint.Id);
    }

    [Fact]
    public async Task UnitOfWork_RollsBackWhenAnActionFails()
    {
        var unitOfWork = _fixture.GetRequiredService<IUnitOfWork>();
        var endpoints = _fixture.GetRequiredService<IMonitoredEndpointRepository>();
        var endpoint = CreateEndpoint();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            unitOfWork.ExecuteInTransactionAsync(async cancellationToken =>
            {
                await endpoints.InsertAsync(endpoint, cancellationToken);
                throw new InvalidOperationException("Forced failure");
            }));

        var loaded = await endpoints.GetByIdAsync(endpoint.Id);
        Assert.Null(loaded);
    }

    [Fact]
    public async Task SeedData_ContainsDevelopmentEndpoints()
    {
        var endpoints = _fixture.GetRequiredService<IMonitoredEndpointRepository>();
        var payments = await endpoints.GetByNameAsync("Payments API");

        Assert.NotNull(payments);
        Assert.Equal("https://api.example.local/payments", payments.BaseUrl);
    }

    private async Task CleanupEndpointAsync(Guid endpointId)
    {
        var buckets = _fixture.GetRequiredService<IMetricBucketRepository>();
        var endpoints = _fixture.GetRequiredService<IMonitoredEndpointRepository>();
        var existing = await buckets.ListAsync(endpointId, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), 0, 100);
        if (existing.Count > 0)
        {
            // Child rows must be removed before the endpoint can be deleted.
            var factory = _fixture.GetRequiredService<PulseWatch.Infrastructure.Persistence.ISqlConnectionFactory>();
            await using var connection = factory.CreateConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM dbo.MetricBucket WHERE EndpointId = @EndpointId";
            command.Parameters.AddWithValue("@EndpointId", endpointId);
            await command.ExecuteNonQueryAsync();
        }

        await endpoints.DeleteAsync(endpointId);
    }

    private static MonitoredEndpoint CreateEndpoint()
    {
        var now = DateTime.UtcNow;
        return new MonitoredEndpoint
        {
            Id = Guid.NewGuid(),
            Name = $"Test Endpoint {Guid.NewGuid():N}",
            BaseUrl = "https://api.example.local/test",
            HttpMethod = "GET",
            Description = "Persistence test endpoint",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private static MetricBucket CreateBucket(Guid endpointId, DateTime bucketTime) => new()
    {
        EndpointId = endpointId,
        BucketTime = bucketTime,
        RequestCount = 10,
        SuccessCount = 9,
        ErrorCount = 1,
        AvgResponseMs = 100,
        MaxResponseMs = 180,
        P95ResponseMs = 150,
        Http5xxCount = 1,
        CreatedAt = DateTime.UtcNow
    };

    private static DateTime TruncateToMinute(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Utc);
}
