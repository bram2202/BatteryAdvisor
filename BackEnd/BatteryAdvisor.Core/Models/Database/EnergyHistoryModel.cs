using BatteryAdvisor.Core.Contracts.Enums;

namespace BatteryAdvisor.Core.Models.Database;

public class EnergyHistoryModel : AbstractEntity
{
    public required string EntityId { get; set; }
    public required EnergyEntityType EntityType { get; set; }
    public required int Year { get; set; }
    public required int Month { get; set; }
    public required double AverageValue { get; set; }
}
