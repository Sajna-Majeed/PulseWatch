using PulseWatch.Application.Abstractions.Persistence;
using PulseWatch.Application.Common.Exceptions;
using PulseWatch.Application.Contracts.Endpoints;
using PulseWatch.Application.Services;
using PulseWatch.Domain.Entities;

namespace PulseWatch.UnitTests;

public sealed class EndpointServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsNormalizedEndpoint()
    {
        var repository = new InMemoryEndpointRepository();
        var service = new EndpointService(repository, new ImmediateUnitOfWork());

        var created = await service.CreateAsync(new CreateEndpointRequest
        {
            Name = " Payments API ",
            BaseUrl = "https://api.example.com/payments/",
            HttpMethod = "get",
            Description = " Primary payments endpoint "
        });

        Assert.Equal("Payments API", created.Name);
        Assert.Equal("https://api.example.com/payments", created.BaseUrl);
        Assert.Equal("GET", created.HttpMethod);
        Assert.Equal("Primary payments endpoint", created.Description);
        Assert.True(created.IsActive);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task CreateAsync_WhenNameAlreadyExists_ThrowsConflict()
    {
        var repository = new InMemoryEndpointRepository();
        var service = new EndpointService(repository, new ImmediateUnitOfWork());
        await service.CreateAsync(CreateRequest("Orders API", "https://api.example.com/orders"));

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(CreateRequest("Orders API", "https://api.example.com/orders-v2")));

        Assert.Equal("An endpoint with the same name already exists.", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenUrlAndMethodAlreadyExist_ThrowsConflict()
    {
        var repository = new InMemoryEndpointRepository();
        var service = new EndpointService(repository, new ImmediateUnitOfWork());
        await service.CreateAsync(CreateRequest("Orders API", "https://api.example.com/orders"));

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(CreateRequest("Orders Backup", "https://api.example.com/orders")));

        Assert.Equal("An endpoint with the same URL and HTTP method already exists.", exception.Message);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ThrowsNotFound()
    {
        var service = new EndpointService(new InMemoryEndpointRepository(), new ImmediateUnitOfWork());

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DisableAndEnable_ToggleMonitoring()
    {
        var repository = new InMemoryEndpointRepository();
        var service = new EndpointService(repository, new ImmediateUnitOfWork());
        var created = await service.CreateAsync(CreateRequest("Inventory API", "https://api.example.com/inventory"));

        var disabled = await service.DisableAsync(created.Id);
        var enabled = await service.EnableAsync(created.Id);

        Assert.False(disabled.IsActive);
        Assert.True(enabled.IsActive);
    }

    [Fact]
    public async Task DeleteAsync_WhenHistoryExists_ThrowsConflict()
    {
        var repository = new InMemoryEndpointRepository();
        var service = new EndpointService(repository, new ImmediateUnitOfWork());
        var created = await service.CreateAsync(CreateRequest("Billing API", "https://api.example.com/billing"));
        repository.DependentIds.Add(created.Id);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(created.Id));
        Assert.Contains("cannot be deleted", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task DeleteAsync_WhenSafe_RemovesEndpoint()
    {
        var repository = new InMemoryEndpointRepository();
        var service = new EndpointService(repository, new ImmediateUnitOfWork());
        var created = await service.CreateAsync(CreateRequest("Catalog API", "https://api.example.com/catalog"));

        await service.DeleteAsync(created.Id);

        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task ListAsync_ReturnsPagedResults()
    {
        var repository = new InMemoryEndpointRepository();
        var service = new EndpointService(repository, new ImmediateUnitOfWork());
        await service.CreateAsync(CreateRequest("Alpha API", "https://api.example.com/alpha"));
        await service.CreateAsync(CreateRequest("Beta API", "https://api.example.com/beta"));
        await service.CreateAsync(CreateRequest("Gamma API", "https://api.example.com/gamma"));

        var page = await service.ListAsync(new EndpointListQuery { Page = 2, PageSize = 2 });

        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(3, page.TotalCount);
        Assert.Single(page.Items);
        Assert.Equal("Gamma API", page.Items[0].Name);
    }

    private static CreateEndpointRequest CreateRequest(string name, string url) => new()
    {
        Name = name,
        BaseUrl = url,
        HttpMethod = "GET"
    };

    private sealed class ImmediateUnitOfWork : IUnitOfWork
    {
        public Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default) => action(cancellationToken);
    }

    private sealed class InMemoryEndpointRepository : IMonitoredEndpointRepository
    {
        public List<MonitoredEndpoint> Items { get; } = [];
        public HashSet<Guid> DependentIds { get; } = [];

        public Task<MonitoredEndpoint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Id == id));

        public Task<MonitoredEndpoint?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.Name == name));

        public Task<MonitoredEndpoint?> GetByUrlAndMethodAsync(
            string baseUrl,
            string httpMethod,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => item.BaseUrl == baseUrl && item.HttpMethod == httpMethod));

        public Task<IReadOnlyList<MonitoredEndpoint>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>(Items.OrderBy(item => item.Name).ToList());

        public Task<IReadOnlyList<MonitoredEndpoint>> ListActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitoredEndpoint>>(Items.Where(item => item.IsActive).OrderBy(item => item.Name).ToList());

        public Task<(IReadOnlyList<MonitoredEndpoint> Items, int TotalCount)> ListPagedAsync(
            string? search,
            bool? isActive,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            var query = Items.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(item =>
                    item.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || item.BaseUrl.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            if (isActive is not null)
            {
                query = query.Where(item => item.IsActive == isActive);
            }

            var filtered = query.OrderBy(item => item.Name).ToList();
            return Task.FromResult<(IReadOnlyList<MonitoredEndpoint>, int)>(
                (filtered.Skip(skip).Take(take).ToList(), filtered.Count));
        }

        public Task<bool> HasDependentDataAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(DependentIds.Contains(id));

        public Task InsertAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default)
        {
            Items.Add(Clone(endpoint));
            return Task.CompletedTask;
        }

        public Task UpdateAsync(MonitoredEndpoint endpoint, CancellationToken cancellationToken = default)
        {
            var index = Items.FindIndex(item => item.Id == endpoint.Id);
            Items[index] = Clone(endpoint);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Items.RemoveAll(item => item.Id == id);
            return Task.CompletedTask;
        }

        private static MonitoredEndpoint Clone(MonitoredEndpoint endpoint) => new()
        {
            Id = endpoint.Id,
            Name = endpoint.Name,
            BaseUrl = endpoint.BaseUrl,
            HttpMethod = endpoint.HttpMethod,
            Description = endpoint.Description,
            IsActive = endpoint.IsActive,
            CreatedAt = endpoint.CreatedAt,
            UpdatedAt = endpoint.UpdatedAt
        };
    }
}
