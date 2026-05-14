using System.Data;
using Microsoft.Data.SqlClient;
using InventoryManagement.Core.Interfaces;

namespace InventoryManagement.Infrastructure.Data;

public class SqlExecutor : ISqlExecutor
{
    private readonly string _connectionString;

    public SqlExecutor(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));
            
        _connectionString = connectionString;
    }

    public async Task<T> ExecuteAsync<T>(Func<IDbConnection, IDbTransaction?, Task<T>> command)
    {
        // Automatically manages and cleans up database connection objects
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        // Establishes a transaction boundary for operations requiring multi-step rollbacks
        using var transaction = connection.BeginTransaction();
        try
        {
            var result = await command(connection, transaction);
            await transaction.CommitAsync();
            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw; // Bubble up exceptions to be intercepted by API controllers or logs
        }
    }
}
