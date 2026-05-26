using BatteryAdvisor.Core.Models.DTO;
using BatteryAdvisor.HA.Contracts.Services;
using Microsoft.AspNetCore.Mvc;

namespace BatteryAdvisor.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class EnergyHistoryController : ControllerBase
{

    private readonly ILogger<EnergyHistoryController> _logger;
    private readonly IEnergyDataService _energyDataService;

    public EnergyHistoryController(IEnergyDataService energyDataService, ILogger<EnergyHistoryController> logger)
    {
        _energyDataService = energyDataService;
        _logger = logger;
    }

    [HttpPost("fetch-energy-history")]
    public async Task<IActionResult> FetchEnergyHistoryData([FromBody] EnergyHistoryRequestDto request)
    {
        try
        {
            await _energyDataService.FetchAndStoreEnergyHistoryDataAsync(request.Start, request.End);
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching and storing energy history data");
            return StatusCode(500, "An error occurred while fetching energy history data.");
        }
    }

    [HttpGet()]
    public async Task<IActionResult> HasEnergyHistoryData()
    {
        try
        {
            var hasData = await _energyDataService.GetEnergyHistoryDataAsync();
            return Ok(hasData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching energy history data");
            return StatusCode(500, "An error occurred while fetching energy history data.");
        }
    }

}