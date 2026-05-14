// Unit/InventoryServiceTests.cs
namespace InventoryManagement.Tests.Unit;

using Xunit;
using Moq;
using System.Data;
using Dapper;
using FluentAssertions;
using InventoryManagement.Core.Models;
using InventoryManagement.Infrastructure.Data;
using InventoryManagement.Core.Interfaces;

public class InventoryServiceTests
{
    private readonly Mock<ISqlExecutor> _mockSqlExecutor;
    private readonly Mock<IDbConnection> _mockDbConnection;
    private readonly InventoryService _inventoryService;

    public InventoryServiceTests()
    {
        _mockSqlExecutor = new Mock<ISqlExecutor>();
        _mockDbConnection = new Mock<IDbConnection>();
        _inventoryService = new InventoryService(_mockSqlExecutor.Object);
    }

    [Fact]
    public async Task GetInventoryCountAsync_ShouldReturnCalculatedDatabaseTotal()
    {
        // Arrange
        const int simulatedTotal = 82;
        
        // Mock intercept pipeline for the dynamic execution wrapper template
        _mockSqlExecutor
            .Setup(x => x.ExecuteAsync(It.IsAny<Func<IDbConnection, IDbTransaction, Task<int>>>()))
            .Returns<Func<IDbConnection, IDbTransaction, Task<int>>>(async callback => 
                await callback(_mockDbConnection.Object, new Mock<IDbTransaction>().Object));

        // Stub out Dapper SQL execution logic directly
        _mockDbConnection.Setup(c => c.QuerySingleAsync<int>(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<IDbTransaction>(), null, null))
                         .ReturnsAsync(simulatedTotal);

        // Act
        var result = await _inventoryService.GetInventoryCountAsync(10, null);

        // Assert
        result.Should().Be(simulatedTotal);
    }
}
