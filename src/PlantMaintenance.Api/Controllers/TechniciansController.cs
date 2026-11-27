using Microsoft.AspNetCore.Mvc;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Services;

namespace PlantMaintenance.Api.Controllers;

[Route("api/technicians")]
public class TechniciansController(ITechnicianService technicians) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TechnicianSummary>>> List(CancellationToken ct) =>
        await technicians.ListAsync(ct);
}
