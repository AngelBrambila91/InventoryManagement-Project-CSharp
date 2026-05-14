using System.Data;

namespace InventoryManagement.Core.Interfaces;

public interface ISqlExecutor
{
    // Executes an isolated, transaction-safe block of code against a database connection
    Task<T> ExecuteAsync<T>(Func<IDbConnection, IDbTransaction?, Task<T>> command);
}
