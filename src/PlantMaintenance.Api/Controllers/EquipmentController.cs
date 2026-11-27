using Microsoft.AspNetCore.Mvc;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Services;

namespace PlantMaintenance.Api.Controllers;

[Route("api/equipment")]
public class EquipmentController(IEquipmentService equipment) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<EquipmentSummary>>> List(CancellationToken ct) =>
        await equipment.ListAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EquipmentDetail>> Get(int id, CancellationToken ct)
    {
        var item = await equipment.GetAsync(id, ct);
        return item is null ? NotFound() : item;
    }
}
