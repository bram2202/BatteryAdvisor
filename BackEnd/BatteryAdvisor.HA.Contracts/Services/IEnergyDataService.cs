using BatteryAdvisor.Core.Models.Database;

namespace BatteryAdvisor.HA.Contracts.Services;

public interface IEnergyDataService
{

    /// <summary>
    /// Fetches energy history data from the database.
    /// </summary>
    /// <returns>An array of <see cref="EnergyHistoryModel"/> representing the energy history data.</returns>
    Task<EnergyHistoryModel[]> GetEnergyHistoryDataAsync();

    /// <summary>
    /// Fetches energy history data from Home Assistant.
    /// And stores it in the database.
    /// </summary>
    /// <param name="start">The start date and time for fetching energy history data.</param>
    /// <param name="end">The end date and time for fetching energy history data.</param>
    Task FetchAndStoreEnergyHistoryDataAsync(string start, string end);

}