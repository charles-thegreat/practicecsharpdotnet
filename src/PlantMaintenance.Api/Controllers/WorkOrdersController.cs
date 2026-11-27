using Microsoft.AspNetCore.Mvc;
using PlantMaintenance.Api.Contracts;
using PlantMaintenance.Api.Domain;
using PlantMaintenance.Api.Services;

namespace PlantMaintenance.Api.Controllers;

[Route("api/work-orders")]
public class WorkOrdersController(IWorkOrderService workOrders) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<WorkOrderListItem>>> List([FromQuery] WorkOrderQuery query, CancellationToken ct) =>
        await workOrders.ListAsync(query, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkOrderDetail>> Get(int id, CancellationToken ct)
    {
        var workOrder = await workOrders.GetAsync(id, ct);
        return workOrder is null ? NotFound() : workOrder;
    }

    [HttpPost]
    public async Task<ActionResult<WorkOrderDetail>> Create(CreateWorkOrderRequest request, CancellationToken ct)
    {
        var result = await workOrders.CreateAsync(request, ct);
        return result.Status == ResultStatus.Ok
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : FromResult(result);
    }

    [HttpPut("{id:int}/technician")]
    public async Task<ActionResult<WorkOrderDetail>> Assign(int id, AssignTechnicianRequest request, CancellationToken ct) =>
        FromResult(await workOrders.AssignAsync(id, request.TechnicianId, ct));

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<WorkOrderDetail>> ChangeStatus(int id, ChangeStatusRequest request, CancellationToken ct) =>
        FromResult(await workOrders.ChangeStatusAsync(id, request, ct));

    [HttpGet("workflow")]
    public ActionResult<IReadOnlyDictionary<WorkOrderStatus, WorkOrderStatus[]>> Workflow() =>
        Ok(WorkOrderRules.AllowedTransitions);
}
