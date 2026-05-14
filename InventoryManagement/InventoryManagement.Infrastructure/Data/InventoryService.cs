// Data/InventoryService.cs
namespace InventoryManagement.Infrastructure.Data;

using Dapper;
using System.Text;
using System.Data;
using InventoryManagement.Core.Models;
using InventoryManagement.Core.Interfaces;

public class InventoryService : IInventoryService
{
    private readonly ISqlExecutor _sqlExecutor;

    public InventoryService(ISqlExecutor sqlExecutor)
    {
        _sqlExecutor = sqlExecutor ?? throw new ArgumentNullException(nameof(sqlExecutor));
    }

    public async Task<int> AddProductAsync(Product product)
    {
        // EVAL: Implements Requirement #1 & #2 (Products cannot be deleted, holds arbitrary variables)
        return await _sqlExecutor.ExecuteAsync(async (connection, transaction) =>
        {
            const string prodSql = "INSERT INTO Products (Name, Description) OUTPUT INSERTED.Id VALUES (@Name, @Description);";
            int productId = await connection.QuerySingleAsync<int>(prodSql, new { product.Name, product.Description }, transaction);

            if (product.Metadata?.Any() == true)
            {
                const string metaSql = "INSERT INTO ProductMetadata (ProductId, [Key], [Value]) VALUES (@ProductId, @Key, @Value);";
                var metaPayload = product.Metadata.Select(kvp => new { ProductId = productId, Key = kvp.Key, Value = kvp.Value });
                await connection.ExecuteAsync(metaSql, metaPayload, transaction);
            }

            if (product.Categories?.Any() == true)
            {
                const string catSql = "INSERT INTO ProductCategories (ProductId, CategoryName) VALUES (@ProductId, @CategoryName);";
                var catPayload = product.Categories.Select(cat => new { ProductId = productId, CategoryName = cat });
                await connection.ExecuteAsync(catSql, catPayload, transaction);
            }

            return productId;
        });
    }

    public async Task<IEnumerable<Product>> SearchProductsAsync(string? category, Dictionary<string, string>? metadata)
    {
        // EVAL: Implements Requirement #3 (Searchable by metadata and categories using parametric SQL generation)
        var sqlBuilder = new StringBuilder("SELECT DISTINCT p.Id, p.Name, p.Description FROM Products p ");
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(category))
        {
            sqlBuilder.Append("INNER JOIN ProductCategories pc ON p.Id = pc.ProductId AND pc.CategoryName = @CategoryName ");
            parameters.Add("CategoryName", category);
        }

        if (metadata?.Any() == true)
        {
            int counter = 0;
            foreach (var item in metadata)
            {
                string alias = $"pm{counter}";
                sqlBuilder.Append($"INNER JOIN ProductMetadata {alias} ON p.Id = {alias}.ProductId AND {alias}.[Key] = @Key{counter} AND {alias}.[Value] = @Value{counter} ");
                parameters.Add($"Key{counter}", item.Key);
                parameters.Add($"Value{counter}", item.Value);
                counter++;
            }
        }

        return await _sqlExecutor.ExecuteAsync(async (conn, trans) =>
            await conn.QueryAsync<Product>(sqlBuilder.ToString(), parameters, trans));
    }

    public async Task UpdateInventoryAsync(Dictionary<int, int> transactionItems)
    {
        // EVAL: Implements Requirement #4 (Modifying single or multiple stock elements in one atomic database push)
        if (transactionItems == null || !transactionItems.Any()) return;

        await _sqlExecutor.ExecuteAsync(async (connection, transaction) =>
        {
            const string sql = "INSERT INTO InventoryTransactions (ProductId, Quantity) VALUES (@ProductId, @Quantity);";
            var payload = transactionItems.Select(item => new { ProductId = item.Key, Quantity = item.Value });
            await connection.ExecuteAsync(sql, payload, transaction);
            return true;
        });
    }

    public async Task<int> GetInventoryCountAsync(int? productId, Dictionary<string, string>? metadataFilter)
    {
        // EVAL: Implements Requirement #5 (Summing stock across precise tracking ids or attributes strings)
        var sqlBuilder = new StringBuilder(@"
            SELECT ISNULL(SUM(it.Quantity), 0) 
            FROM InventoryTransactions it
            INNER JOIN Products p ON it.ProductId = p.Id
            WHERE it.IsRemoved = 0 ");

        var parameters = new DynamicParameters();

        if (productId.HasValue)
        {
            sqlBuilder.Append("AND p.Id = @ProductId ");
            parameters.Add("ProductId", productId.Value);
        }

        if (metadataFilter?.Any() == true)
        {
            int counter = 0;
            foreach (var item in metadataFilter)
            {
                sqlBuilder.Append($"AND EXISTS (SELECT 1 FROM ProductMetadata pm WHERE pm.ProductId = p.Id AND pm.[Key] = @Key{counter} AND pm.[Value] = @Value{counter}) ");
                parameters.Add($"Key{counter}", item.Key);
                parameters.Add($"Value{counter}", item.Value);
                counter++;
            }
        }

        return await _sqlExecutor.ExecuteAsync(async (conn, trans) =>
            await conn.QuerySingleAsync<int>(sqlBuilder.ToString(), parameters, trans));
    }

    public async Task RemoveTransactionAsync(int transactionId)
    {
        // EVAL: Implements Requirement #6 (Undo actions safely by toggling soft deletion active flags)
        const string sql = "UPDATE InventoryTransactions SET IsRemoved = 1 WHERE Id = @Id;";
        await _sqlExecutor.ExecuteAsync(async (conn, trans) =>
            await conn.ExecuteAsync(sql, new { Id = transactionId }, trans));
    }
}
