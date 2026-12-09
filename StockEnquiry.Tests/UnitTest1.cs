using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockEnquiry.API.Controllers;
using StockEnquiry.API.Data;
using StockEnquiry.API.DTOs;
using StockEnquiry.API.Models;

namespace StockEnquiry.Tests;

public class UnitTest1
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetStock_WhitespacePartNumber_ReturnsBadRequest(string partNumber)
    {
        await using var context = CreateContext();
        var controller = new StockController(context);

        var result = await controller.GetStock(partNumber);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetStock_KnownPart_ReturnsStockDetailsAndTotals()
    {
        await using var context = CreateContext();
        var part = new Part
        {
            PartNumber = "ABC-123",
            Description = "Test part",
            UOM = "EA",
            StockDetails =
            [
                new StockDetail
                {
                    StockId = 1,
                    PartNumber = "ABC-123",
                    Location = "A-01",
                    LocationType = "Warehouse",
                    AvailableQty = 12,
                    ReservedQty = 3
                },
                new StockDetail
                {
                    StockId = 2,
                    PartNumber = "ABC-123",
                    Location = "A-02",
                    LocationType = "Bin",
                    AvailableQty = 8,
                    ReservedQty = 2
                }
            ]
        };

        context.Parts.Add(part);
        await context.SaveChangesAsync();

        var controller = new StockController(context);

        var result = await controller.GetStock("  abc-123  ");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<StockResponseDto>(okResult.Value);
        Assert.Equal("ABC-123", response.PartNumber);
        Assert.Equal("Test part", response.Description);
        Assert.Equal(20, response.TotalAvailable);
        Assert.Equal(5, response.TotalReserved);
        Assert.Equal(2, response.StockDetails.Count);
        Assert.All(response.StockDetails, item => Assert.Equal("EA", item.UOM));
        Assert.Contains(response.StockDetails, item =>
            item.Location == "A-01" &&
            item.LocationType == "Warehouse" &&
            item.AvailableQty == 12 &&
            item.ReservedQty == 3);
    }

    [Fact]
    public async Task GetStock_UnknownPart_ReturnsNotFound()
    {
        await using var context = CreateContext();
        var controller = new StockController(context);

        var result = await controller.GetStock("missing");

        Assert.IsType<NotFoundObjectResult>(result);
    }

    private static StockDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<StockDbContext>()
            .UseInMemoryDatabase($"StockEnquiryTests-{Guid.NewGuid()}")
            .Options;

        return new StockDbContext(options);
    }
}
