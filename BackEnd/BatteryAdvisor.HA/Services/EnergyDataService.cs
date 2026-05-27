using BatteryAdvisor.Core.Contracts.Enums;
using BatteryAdvisor.Core.Contracts.Services;
using BatteryAdvisor.Core.Database;
using BatteryAdvisor.Core.Models.Database;
using BatteryAdvisor.HA.Contracts.Clients;
using BatteryAdvisor.HA.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BatteryAdvisor.HA.Services;


public class EnergyDataService : IEnergyDataService
{
    private readonly IWebSocketClient _homeAssistantWebSocketClient;
    private readonly ILogger<EnergyDataService> _logger;
    private readonly BatteryAdvisorContext _context;
    private readonly string[]? _powerConsumptionEntities;
    private readonly string[]? _powerProductionEntities;
    private readonly string[]? _pvEntities;


    public EnergyDataService(
        IConfigurationService configurationService,
        IWebSocketClient homeAssistantWebSocketClient,
        BatteryAdvisorContext context,
        ILogger<EnergyDataService> logger)
    {
        _homeAssistantWebSocketClient = homeAssistantWebSocketClient;
        _context = context;
        _logger = logger;

        // Load the power consumption entity IDs from configuration
        var powerConsumptionEntitiesConfig = configurationService.GetConfigurationAsync(ConfigurationKeys.HomeAssistantPowerConsumptionEntities).GetAwaiter().GetResult();
        _powerConsumptionEntities = powerConsumptionEntitiesConfig?.Value?.Split(',').Select(id => id.Trim()).Where(id => !string.IsNullOrEmpty(id)).ToArray();

        // Load the power production entity IDs from configuration
        var powerProductionEntitiesConfig = configurationService.GetConfigurationAsync(ConfigurationKeys.HomeAssistantPowerProductionEntities).GetAwaiter().GetResult();
        _powerProductionEntities = powerProductionEntitiesConfig?.Value?.Split(',').Select(id => id.Trim()).Where(id => !string.IsNullOrEmpty(id)).ToArray();

        // Load the PV entity IDs from configuration
        var pvEntitiesConfig = configurationService.GetConfigurationAsync(ConfigurationKeys.HomeAssistantPvEntities).GetAwaiter().GetResult();
        _pvEntities = pvEntitiesConfig?.Value?.Split(',').Select(id => id.Trim()).Where(id => !string.IsNullOrEmpty(id)).ToArray();
    }

    public Task<EnergyHistoryModel[]> GetEnergyHistoryDataAsync()
    {
        return _context.EnergyHistory.ToArrayAsync();
    }
    
    public async Task FetchAndStoreEnergyHistoryDataAsync(string start, string end)
    {
        await ClearDataAsync();
        await FetchAndStoreForEntitiesAsync(_powerConsumptionEntities, EnergyEntityType.PowerConsumption, start, end);
        await FetchAndStoreForEntitiesAsync(_powerProductionEntities, EnergyEntityType.PowerProduction, start, end);
        await FetchAndStoreForEntitiesAsync(_pvEntities, EnergyEntityType.PV, start, end);
    }

    /// <summary>
    /// Clears all existing energy history data from the database before fetching new data.
    /// </summary>
    private async Task ClearDataAsync()
    {
        var allData = await _context.EnergyHistory.ToListAsync();
        _context.EnergyHistory.RemoveRange(allData);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Gets energy history data for the specified entities and stores it in the database.
    /// </summary>
    /// <param name="entities">The array of entity IDs to fetch data for.</param>
    /// <param name="entityType">The type of energy entity.</param>
    /// <param name="start">The start date of the range.</param>
    /// <param name="end">The end date of the range.</param>
    private async Task FetchAndStoreForEntitiesAsync(string[]? entities, EnergyEntityType entityType, string start, string end)
    {
        if (entities == null || entities.Length == 0)
            return;

        foreach (var entityId in entities)
        {
            _logger.LogInformation("Fetching energy history for entity {EntityId} ({EntityType})", entityId, entityType);

            var statistics = await _homeAssistantWebSocketClient.GetStatisticsDuringPeriod(entityId, start, end);

            if (statistics == null || statistics.Length == 0)
            {
                _logger.LogWarning("No statistics returned for entity {EntityId}", entityId);
                continue;
            }

            var monthlyAverages = statistics
                .GroupBy(s => new
                {
                    Month = DateTimeOffset.FromUnixTimeMilliseconds(s.Start).UtcDateTime.Month,
                    Year = DateTimeOffset.FromUnixTimeMilliseconds(s.Start).UtcDateTime.Year
                })
                .Select(g => new { g.Key.Month, g.Key.Year, AverageValue = g.Average(s => s.Change) });

            foreach (var monthly in monthlyAverages)
            {
                var existing = await _context.EnergyHistory
                    .SingleOrDefaultAsync(e =>
                        e.EntityId == entityId &&
                        e.EntityType == entityType &&
                        e.Year == monthly.Year &&
                        e.Month == monthly.Month);

                if (existing is null)
                {
                    await _context.EnergyHistory.AddAsync(new EnergyHistoryModel
                    {
                        Id = Guid.NewGuid(),
                        EntityId = entityId,
                        EntityType = entityType,
                        Year = monthly.Year,
                        Month = monthly.Month,
                        AverageValue = monthly.AverageValue
                    });
                }
                else
                {
                    existing.AverageValue = monthly.AverageValue;
                    _context.EnergyHistory.Update(existing);
                }
            }
        }

        await _context.SaveChangesAsync();
    }


}