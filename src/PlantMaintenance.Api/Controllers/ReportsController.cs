using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Services;

namespace PlantMaintenance.Api.Controllers;

[Route("api/reports")]
public class ReportsController(IReportService reports) : ApiControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<Dashboard>> Dashboard(CancellationToken ct) =>
        await reports.GetDashboardAsync(ct);

    [HttpGet("repair-time")]
    public async Task<ActionResult<RepairTimeReport>> RepairTime([FromQuery, Range(1, 730)] int days = 90, CancellationToken ct = default) =>
        await reports.GetRepairTimeAsync(days, ct);
}
