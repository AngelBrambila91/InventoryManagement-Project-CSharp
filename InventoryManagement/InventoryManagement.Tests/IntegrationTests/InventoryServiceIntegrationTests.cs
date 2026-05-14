// IntegrationTests/InventoryServiceIntegrationTests.cs
using Microsoft.Data.SqlClient;
using FluentAssertions;
using Xunit;
using InventoryManagement.Core.Interfaces;
using InventoryManagement.Infrastructure.Data;
using InventoryManagement.Core.Models;

[Collection("DatabaseCollection")]
public class InventoryServiceIntegrationTests : IAsyncDisposable
{
    private readonly DatabaseFixture _fixture;
    private readonly SqlConnection _connection;
    private readonly ISqlExecutor _sqlExecutor; // Custom wrapper executing inner database scope actions
    private readonly InventoryService _service;

    public InventoryServiceIntegrationTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
        _connection = new SqlConnection(DatabaseFixture.ConnectionString);
        _connection.Open();

        // Concrete test executor setup wrapper implementation
        _sqlExecutor = new TestSqlExecutor(_connection);
        _service = new InventoryService(_sqlExecutor);
    }

    [Fact]
    public async Task SearchProductsAsync_ShouldFilterByArbitraryMetadata_FromDatabase()
    {
        // Arrange
        var product1 = new Product { Name = "Red Shirt" };
        product1.Metadata.Add("Color", "Red");
        product1.Metadata.Add("Size", "M");

        var product2 = new Product { Name = "Blue Shirt" };
        product2.Metadata.Add("Color", "Blue");

        await _service.AddProductAsync(product1);
        await _service.AddProductAsync(product2);

        var filter = new Dictionary<string, string> { { "Color", "Red" } };

        // Act
        var results = await _service.SearchProductsAsync(category: null, metadata: filter);

        // Assert
        results.Should().ContainSingle();
        results.First().Name.Should().Be("Red Shirt");
    }

    [Fact]
    public async Task UpdateInventory_ShouldAccuratelyTrackBalances_WithUndoCalculations()
    {
        // Arrange
        var product = new Product { Name = "Screwdriver" };
        int productId = await _service.AddProductAsync(product);

        // Act (Stock up 10, dispatch 3)
        await _service.UpdateInventoryAsync(productId, 10, null);
        await _service.UpdateInventoryAsync(productId, -3, null);

        // Assert base balance
        int currentCount = await _service.GetInventoryCountAsync(productId, null);
        currentCount.Should().Be(7);
    }

    public async ValueTask DisposeAsync()
    {
        _connection.Dispose();
        await _fixture.ResetDatabaseAsync(); // Wipe state cleanly for the next execution line
    }
}

// Concrete helper class simulating the context loop structure inside automated pipelines
public class TestSqlExecutor : ISqlExecutor
{
    private readonly SqlConnection _conn;
    public TestSqlExecutor(SqlConnection conn) => _conn = conn;

    public async Task<T> ExecuteAsync<T>(Func<System.Data.IDbConnection, System.Data.IDbTransaction, Task<T>> command)
    {
        using var transaction = _conn.BeginTransaction();
        try
        {
            var result = await command(_conn, transaction);
            transaction.Commit();
            return result;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}
