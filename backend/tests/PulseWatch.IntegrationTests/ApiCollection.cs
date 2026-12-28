using Microsoft.AspNetCore.Mvc.Testing;

namespace PulseWatch.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<WebApplicationFactory<Program>>
{
    public const string Name = "Api";
}
