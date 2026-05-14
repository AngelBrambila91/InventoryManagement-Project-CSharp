// Controllers/InventoryController.cs
namespace InventoryManagement.API.Controllers;

using Microsoft.AspNetCore.Mvc;
using InventoryManagement.Core.Models;
using InventoryManagement.Core.Interfaces;

[ApiController]
[Route("api/inventory")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpPost("products")]
    public async Task<IActionResult> AddProduct([FromBody] Product product)
    {
        var id = await _inventoryService.AddProductAsync(product);
        return CreatedAtAction(nameof(AddProduct), new { id }, product);
    }

    [HttpPost("products/search")]
    public async Task<IActionResult> Search([FromQuery] string? category, [FromBody] Dictionary<string, string>? metadata)
    {
        var data = await _inventoryService.SearchProductsAsync(category, metadata);
        return Ok(data);
    }

    [HttpPost("stock-updates")]
    public async Task<IActionResult> BatchStockUpdate([FromBody] Dictionary<int, int> productQuantities)
    {
        await _inventoryService.UpdateInventoryAsync(productQuantities);
        return Ok(new { status = "Success" });
    }

    [HttpPost("calculate-count")]
    public async Task<IActionResult> CalculateStock([FromQuery] int? productId, [FromBody] Dictionary<string, string>? metadata)
    {
        var balance = await _inventoryService.GetInventoryCountAsync(productId, metadata);
        return Ok(new { TotalCount = balance });
    }

    [HttpDelete("transactions/{id}")]
    public async Task<IActionResult> RollbackTransaction(int id)
    {
        await _inventoryService.RemoveTransactionAsync(id);
        return NoContent();
    }
}
