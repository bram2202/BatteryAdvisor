using BatteryAdvisor.Core.Contracts.Enums;
using BatteryAdvisor.Core.Contracts.Models;
using BatteryAdvisor.Core.Contracts.Services;
using BatteryAdvisor.Core.Database;
using BatteryAdvisor.Core.Models.Database;
using BatteryAdvisor.Core.Models.HomeAssistant;
using BatteryAdvisor.HA.Contracts.Clients;
using BatteryAdvisor.HA.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BatteryAdvisor.HA.Tests.Services;

public class EnergyDataServiceTests
{
    private static BatteryAdvisorContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<BatteryAdvisorContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new BatteryAdvisorContext(options);
    }

    [Fact]
    public async Task GetEnergyHistoryDataAsync_ReturnsAllEnergyHistoryData()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService();
        var webSocketClient = new FakeWebSocketClient();
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        var historyData = new[]
        {
            new EnergyHistoryModel
            {
                Id = Guid.NewGuid(),
                EntityId = "sensor.power_consumption",
                EntityType = EnergyEntityType.PowerConsumption,
                Year = 2026,
                Month = 1,
                AverageValue = 100.5
            },
            new EnergyHistoryModel
            {
                Id = Guid.NewGuid(),
                EntityId = "sensor.power_production",
                EntityType = EnergyEntityType.PowerProduction,
                Year = 2026,
                Month = 1,
                AverageValue = 80.3
            }
        };

        await context.EnergyHistory.AddRangeAsync(historyData);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GetEnergyHistoryDataAsync();

        // Assert
        Assert.Equal(2, result.Length);
        
        var powerConsumption = result.First(r => r.EntityId == "sensor.power_consumption");
        Assert.Equal(100.5, powerConsumption.AverageValue, precision: 2);
        
        var powerProduction = result.First(r => r.EntityId == "sensor.power_production");
        Assert.Equal(80.3, powerProduction.AverageValue, precision: 2);
    }

    [Fact]
    public async Task GetEnergyHistoryDataAsync_ReturnsEmptyArray_WhenNoDataExists()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService();
        var webSocketClient = new FakeWebSocketClient();
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        var result = await service.GetEnergyHistoryDataAsync();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_ClearsExistingData()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "sensor.power",
            powerProduction: "",
            pv: ""
        );
        var webSocketClient = new FakeWebSocketClient();
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Add existing data
        await context.EnergyHistory.AddAsync(new EnergyHistoryModel
        {
            Id = Guid.NewGuid(),
            EntityId = "sensor.old",
            EntityType = EnergyEntityType.PowerConsumption,
            Year = 2025,
            Month = 12,
            AverageValue = 50.0
        });
        await context.SaveChangesAsync();

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var allData = await context.EnergyHistory.ToArrayAsync();
        Assert.DoesNotContain(allData, d => d.EntityId == "sensor.old");
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_FetchesAndStoresDataForPowerConsumptionEntities()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "sensor.power_consumption",
            powerProduction: "",
            pv: ""
        );

        var statistics = new[]
        {
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                End = new DateTimeOffset(2026, 1, 15, 13, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 10.5,
                Sum = 100
            },
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 1, 16, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                End = new DateTimeOffset(2026, 1, 16, 13, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 20.5,
                Sum = 200
            }
        };

        var webSocketClient = new FakeWebSocketClient(statistics);
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Single(result);
        Assert.Equal("sensor.power_consumption", result[0].EntityId);
        Assert.Equal(EnergyEntityType.PowerConsumption, result[0].EntityType);
        Assert.Equal(2026, result[0].Year);
        Assert.Equal(1, result[0].Month);
        Assert.Equal(15.5, result[0].AverageValue); // Average of 10.5 and 20.5
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_FetchesAndStoresDataForPowerProductionEntities()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "",
            powerProduction: "sensor.power_production",
            pv: ""
        );

        var statistics = new[]
        {
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 2, 10, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                End = new DateTimeOffset(2026, 2, 10, 13, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 5.0,
                Sum = 50
            }
        };

        var webSocketClient = new FakeWebSocketClient(statistics);
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-02-01T00:00:00Z", "2026-02-28T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Single(result);
        Assert.Equal("sensor.power_production", result[0].EntityId);
        Assert.Equal(EnergyEntityType.PowerProduction, result[0].EntityType);
        Assert.Equal(2026, result[0].Year);
        Assert.Equal(2, result[0].Month);
        Assert.Equal(5.0, result[0].AverageValue);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_FetchesAndStoresDataForPvEntities()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "",
            powerProduction: "",
            pv: "sensor.pv_generation"
        );

        var statistics = new[]
        {
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 3, 5, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                End = new DateTimeOffset(2026, 3, 5, 13, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 15.0,
                Sum = 150
            }
        };

        var webSocketClient = new FakeWebSocketClient(statistics);
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-03-01T00:00:00Z", "2026-03-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Single(result);
        Assert.Equal("sensor.pv_generation", result[0].EntityId);
        Assert.Equal(EnergyEntityType.PV, result[0].EntityType);
        Assert.Equal(2026, result[0].Year);
        Assert.Equal(3, result[0].Month);
        Assert.Equal(15.0, result[0].AverageValue);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_HandlesMultipleEntitiesOfSameType()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "sensor.power1, sensor.power2",
            powerProduction: "",
            pv: ""
        );

        var statistics = new[]
        {
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                End = new DateTimeOffset(2026, 1, 15, 13, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 10.0,
                Sum = 100
            }
        };

        var webSocketClient = new FakeWebSocketClient(statistics);
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Equal(2, result.Length);
        Assert.Contains(result, r => r.EntityId == "sensor.power1");
        Assert.Contains(result, r => r.EntityId == "sensor.power2");
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_GroupsDataByMonthAndYear()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "sensor.power",
            powerProduction: "",
            pv: ""
        );

        var statistics = new[]
        {
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 10.0,
                Sum = 100,
                End = 0
            },
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 1, 20, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 20.0,
                Sum = 200,
                End = 0
            },
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 2, 5, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 30.0,
                Sum = 300,
                End = 0
            }
        };

        var webSocketClient = new FakeWebSocketClient(statistics);
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-02-28T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Equal(2, result.Length);
        
        var januaryData = result.First(r => r.Month == 1);
        Assert.Equal(15.0, januaryData.AverageValue); // Average of 10.0 and 20.0
        
        var februaryData = result.First(r => r.Month == 2);
        Assert.Equal(30.0, februaryData.AverageValue);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_CreatesNewRecordsAfterClear()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "sensor.power",
            powerProduction: "",
            pv: ""
        );

        var existingId = Guid.NewGuid();
        await context.EnergyHistory.AddAsync(new EnergyHistoryModel
        {
            Id = existingId,
            EntityId = "sensor.power",
            EntityType = EnergyEntityType.PowerConsumption,
            Year = 2026,
            Month = 1,
            AverageValue = 50.0
        });
        await context.SaveChangesAsync();

        var statistics = new[]
        {
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 100.0,
                Sum = 100,
                End = 0
            }
        };

        var webSocketClient = new FakeWebSocketClient(statistics);
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Single(result);
        Assert.NotEqual(existingId, result[0].Id); // New record created after clear
        Assert.Equal(100.0, result[0].AverageValue, precision: 2);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_SkipsEmptyEntityConfiguration()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "",
            powerProduction: "",
            pv: ""
        );

        var webSocketClient = new FakeWebSocketClient();
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Empty(result);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_SkipsNullEntityConfiguration()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: null,
            powerProduction: null,
            pv: null
        );

        var webSocketClient = new FakeWebSocketClient();
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Empty(result);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_SkipsEntitiesWithNoStatistics()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: "sensor.no_data",
            powerProduction: "",
            pv: ""
        );

        var webSocketClient = new FakeWebSocketClient(Array.Empty<StatisticsDuringPeriodModel>());
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Empty(result);
    }

    [Fact]
    public async Task FetchAndStoreEnergyHistoryDataAsync_TrimsEntityIds()
    {
        // Arrange
        await using var context = CreateDbContext();
        var configService = new FakeConfigurationService(
            powerConsumption: " sensor.power1 , sensor.power2 ",
            powerProduction: "",
            pv: ""
        );

        var statistics = new[]
        {
            new StatisticsDuringPeriodModel
            {
                Start = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                Change = 10.0,
                Sum = 100,
                End = 0
            }
        };

        var webSocketClient = new FakeWebSocketClient(statistics);
        var service = new EnergyDataService(configService, webSocketClient, context, NullLogger<EnergyDataService>.Instance);

        // Act
        await service.FetchAndStoreEnergyHistoryDataAsync("2026-01-01T00:00:00Z", "2026-01-31T23:59:59Z");

        // Assert
        var result = await context.EnergyHistory.ToArrayAsync();
        Assert.Equal(2, result.Length);
        Assert.All(result, r => Assert.DoesNotContain(" ", r.EntityId));
    }

    private sealed class FakeWebSocketClient : IWebSocketClient
    {
        private readonly StatisticsDuringPeriodModel[] _statistics;

        public FakeWebSocketClient(StatisticsDuringPeriodModel[]? statistics = null)
        {
            _statistics = statistics ?? Array.Empty<StatisticsDuringPeriodModel>();
        }

        public Task<StatisticsDuringPeriodModel[]> GetStatisticsDuringPeriod(string statisticId, string startTime, string endTime)
            => Task.FromResult(_statistics);

        public Task<StaticIdModel[]> GetStatisticIds()
            => throw new NotSupportedException();

        public Task<EntityModel[]> GetEntities()
            => throw new NotSupportedException();
    }

    private sealed class FakeConfigurationService : IConfigurationService
    {
        private readonly string? _powerConsumption;
        private readonly string? _powerProduction;
        private readonly string? _pv;

        public FakeConfigurationService(
            string? powerConsumption = null,
            string? powerProduction = null,
            string? pv = null)
        {
            _powerConsumption = powerConsumption;
            _powerProduction = powerProduction;
            _pv = pv;
        }

        public Task<ConfigurationReadModel?> GetConfigurationAsync(ConfigurationKeys key)
        {
            var value = key switch
            {
                ConfigurationKeys.HomeAssistantPowerConsumptionEntities => _powerConsumption,
                ConfigurationKeys.HomeAssistantPowerProductionEntities => _powerProduction,
                ConfigurationKeys.HomeAssistantPvEntities => _pv,
                _ => null
            };

            if (value == null)
                return Task.FromResult<ConfigurationReadModel?>(null);

            return Task.FromResult<ConfigurationReadModel?>(new ConfigurationReadModel
            {
                Name = key,
                Value = value
            });
        }

        public Task AddOrUpdateAsync(ConfigurationCreateModel configuration) => Task.CompletedTask;
        public Task<IEnumerable<ConfigurationReadModel>> GetAllConfigurationsAsync(bool maskSensitiveValues = false)
            => Task.FromResult(Enumerable.Empty<ConfigurationReadModel>());
        public Task UpdateConfigurationAsync(ConfigurationCreateModel configuration) => Task.CompletedTask;
        public Task DeleteConfigurationAsync(ConfigurationKeys key) => Task.CompletedTask;
    }
}
