using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;

namespace OrderManagement.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WorkOrdersController(IWorkOrderService workOrderService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<WorkOrderResponse>>> GetAll(CancellationToken ct)
        => Ok(await workOrderService.GetAllAsync(ct));

        [HttpGet("paged")]
        public async Task<ActionResult<PagedResult<WorkOrderResponse>>> GetPaged(
            [FromQuery] WorkOrderQueryParameters query,
            CancellationToken ct)
            => Ok(await workOrderService.GetPagedAsync(query, ct));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<WorkOrderResponse>> GetById(Guid id, CancellationToken ct)
        {
            var item = await workOrderService.GetByIdAsync(id, ct);
            return item is null ? NotFound() : Ok(item);
        }

        [HttpPost]
        public async Task<ActionResult<WorkOrderResponse>> Create(
            [FromBody] CreateWorkOrderRequest request,
            CancellationToken ct)
        {
            var created = await workOrderService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<WorkOrderResponse>> Update(
            Guid id,
            [FromBody] UpdateWorkOrderRequest request,
            CancellationToken ct)
        {
            var updated = await workOrderService.UpdateAsync(id, request, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPost("{id:guid}/assign")]
        public async Task<ActionResult<WorkOrderResponse>> AssignTechnician(
            Guid id,
            [FromBody] AssignTechnicianRequest request,
            CancellationToken ct)
        {
            var updated = await workOrderService.AssignTechnicianAsync(id, request.TechnicianId, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPost("{id:guid}/unassign")]
        public async Task<ActionResult<WorkOrderResponse>> UnassignTechnician(Guid id, CancellationToken ct)
        {
            var updated = await workOrderService.UnassignTechnicianAsync(id, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
            => await workOrderService.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
}
