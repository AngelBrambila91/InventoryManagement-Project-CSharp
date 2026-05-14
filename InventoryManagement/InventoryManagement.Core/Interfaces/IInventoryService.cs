// Interfaces/IInventoryService.cs
namespace InventoryManagement.Core.Interfaces;

using InventoryManagement.Core.Models;

public interface IInventoryService
{
    Task<int> AddProductAsync(Product product);
    Task<IEnumerable<Product>> SearchProductsAsync(string? category, Dictionary<string, string>? metadata);
    Task UpdateInventoryAsync(Dictionary<int, int> transactionItems);
    Task<int> GetInventoryCountAsync(int? productId, Dictionary<string, string>? metadataFilter);
    Task RemoveTransactionAsync(int transactionId);
}