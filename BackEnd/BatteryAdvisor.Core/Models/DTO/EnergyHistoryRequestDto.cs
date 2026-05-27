namespace BatteryAdvisor.Core.Models.DTO;

public class EnergyHistoryRequestDto
{
    public required string Start { get; set; }
    public required string End { get; set; }
}