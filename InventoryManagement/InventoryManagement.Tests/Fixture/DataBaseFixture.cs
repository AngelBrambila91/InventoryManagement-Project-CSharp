// Fixtures/DatabaseFixture.cs
using Microsoft.Data.SqlClient;
using Xunit;

public class DatabaseFixture : IAsyncLifetime
{
    // EVAL: Point this directly to your developer SQL Express or LocalDB test instances
    public const string ConnectionString = "Server=(localdb)\\mssqllocaldb;Database=InventoryTestDb;Trusted_Connection=True;MultipleActiveResultSets=true";

    public async Task InitializeAsync()
    {
        using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
    }

    public Task ResetDatabaseAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition("DatabaseCollection")]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture> { }
