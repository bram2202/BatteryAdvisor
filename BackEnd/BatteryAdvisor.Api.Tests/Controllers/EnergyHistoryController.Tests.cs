using BatteryAdvisor.Api.Controllers;
using BatteryAdvisor.Core.Contracts.Enums;
using BatteryAdvisor.Core.Models.Database;
using BatteryAdvisor.Core.Models.DTO;
using BatteryAdvisor.HA.Contracts.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace BatteryAdvisor.Api.Tests.Controllers;

public class EnergyHistoryControllerTests
{
    [Fact]
    public async Task FetchEnergyHistoryData_ReturnsOk_WhenFetchSucceeds()
    {
        // Arrange
        var request = new EnergyHistoryRequestDto
        {
            Start = "2024-01-01T00:00:00Z",
            End = "2024-12-31T23:59:59Z"
        };

        var energyDataServiceMock = new Mock<IEnergyDataService>();
        energyDataServiceMock
            .Setup(s => s.FetchAndStoreEnergyHistoryDataAsync(request.Start, request.End))
            .Returns(Task.CompletedTask);

        var loggerMock = new Mock<ILogger<EnergyHistoryController>>();
        var controller = new EnergyHistoryController(energyDataServiceMock.Object, loggerMock.Object);

        // Act
        var actionResult = await controller.FetchEnergyHistoryData(request);

        // Assert
        Assert.IsType<OkResult>(actionResult);
        energyDataServiceMock.Verify(
            s => s.FetchAndStoreEnergyHistoryDataAsync(request.Start, request.End),
            Times.Once);
    }

    [Fact]
    public async Task FetchEnergyHistoryData_ReturnsStatusCode500_WhenServiceThrowsException()
    {
        // Arrange
        var request = new EnergyHistoryRequestDto
        {
            Start = "2024-01-01T00:00:00Z",
            End = "2024-12-31T23:59:59Z"
        };

        var energyDataServiceMock = new Mock<IEnergyDataService>();
        energyDataServiceMock
            .Setup(s => s.FetchAndStoreEnergyHistoryDataAsync(request.Start, request.End))
            .ThrowsAsync(new InvalidOperationException("Service error"));

        var loggerMock = new Mock<ILogger<EnergyHistoryController>>();
        var controller = new EnergyHistoryController(energyDataServiceMock.Object, loggerMock.Object);

        // Act
        var actionResult = await controller.FetchEnergyHistoryData(request);

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(500, statusCodeResult.StatusCode);
        Assert.Equal("An error occurred while fetching energy history data.", statusCodeResult.Value);
    }

    [Fact]
    public async Task GetEnergyHistoryData_ReturnsOk_WithServiceResult()
    {
        // Arrange
        var energyHistoryData = new[]
        {
            new EnergyHistoryModel
            {
                Id = Guid.NewGuid(),
                EntityId = "sensor.energy_consumption",
                EntityType = EnergyEntityType.PowerConsumption,
                Year = 2024,
                Month = 1,
                AverageValue = 150.5
            },
            new EnergyHistoryModel
            {
                Id = Guid.NewGuid(),
                EntityId = "sensor.energy_production",
                EntityType = EnergyEntityType.PowerProduction,
                Year = 2024,
                Month = 1,
                AverageValue = 200.75
            }
        };

        var energyDataServiceMock = new Mock<IEnergyDataService>();
        energyDataServiceMock
            .Setup(s => s.GetEnergyHistoryDataAsync())
            .ReturnsAsync(energyHistoryData);

        var loggerMock = new Mock<ILogger<EnergyHistoryController>>();
        var controller = new EnergyHistoryController(energyDataServiceMock.Object, loggerMock.Object);

        // Act
        var actionResult = await controller.GetEnergyHistoryData();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var response = Assert.IsAssignableFrom<EnergyHistoryModel[]>(okResult.Value);

        Assert.Equal(2, response.Length);
        Assert.Contains(response, e => e.EntityId == "sensor.energy_consumption" && Math.Abs(e.AverageValue - 150.5) < 0.001);
        Assert.Contains(response, e => e.EntityId == "sensor.energy_production" && Math.Abs(e.AverageValue - 200.75) < 0.001);
    }

    [Fact]
    public async Task GetEnergyHistoryData_ReturnsOk_WithEmptyArray_WhenNoDataExists()
    {
        // Arrange
        var energyHistoryData = Array.Empty<EnergyHistoryModel>();

        var energyDataServiceMock = new Mock<IEnergyDataService>();
        energyDataServiceMock
            .Setup(s => s.GetEnergyHistoryDataAsync())
            .ReturnsAsync(energyHistoryData);

        var loggerMock = new Mock<ILogger<EnergyHistoryController>>();
        var controller = new EnergyHistoryController(energyDataServiceMock.Object, loggerMock.Object);

        // Act
        var actionResult = await controller.GetEnergyHistoryData();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var response = Assert.IsAssignableFrom<EnergyHistoryModel[]>(okResult.Value);

        Assert.Empty(response);
    }

    [Fact]
    public async Task GetEnergyHistoryData_ReturnsStatusCode500_WhenServiceThrowsException()
    {
        // Arrange
        var energyDataServiceMock = new Mock<IEnergyDataService>();
        energyDataServiceMock
            .Setup(s => s.GetEnergyHistoryDataAsync())
            .ThrowsAsync(new Exception("Database connection error"));

        var loggerMock = new Mock<ILogger<EnergyHistoryController>>();
        var controller = new EnergyHistoryController(energyDataServiceMock.Object, loggerMock.Object);

        // Act
        var actionResult = await controller.GetEnergyHistoryData();

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(500, statusCodeResult.StatusCode);
        Assert.Equal("An error occurred while fetching energy history data.", statusCodeResult.Value);
    }
}
