// Models/Product.cs
namespace InventoryManagement.Core.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> Categories { get; set; } = new();
    public Dictionary<string, string> Metadata { get; set; } = new();
}