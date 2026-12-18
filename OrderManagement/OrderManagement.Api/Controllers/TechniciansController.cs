using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;

namespace OrderManagement.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class TechniciansController(ITechnicianService technicianService) : ControllerBase
    {
        // [OutputCache(PolicyName = ServiceExtensions.TechniciansCachePolicy)]
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<TechnicianResponse>>> GetAll(CancellationToken ct)
            => Ok(await technicianService.GetAllAsync(ct));

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TechnicianResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TechnicianResponse>> GetById(Guid id, CancellationToken ct)
        {
            var item = await technicianService.GetByIdAsync(id, ct);
            return item is null ? NotFound() : Ok(item);
        }

        // [OutputCache(PolicyName = ServiceExtensions.TechniciansCachePolicy)]
        [HttpGet("paged")]
        public async Task<ActionResult<PagedResult<TechnicianResponse>>> GetPaged(
            [FromQuery] TechnicianQueryParameters query,
            CancellationToken ct)
            => Ok(await technicianService.GetPagedAsync(query, ct));

        [HttpPost]
        [ProducesResponseType(typeof(TechnicianResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<TechnicianResponse>> Create(
            [FromBody] CreateTechnicianRequest request,
            CancellationToken ct)
        {
            var created = await technicianService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<TechnicianResponse>> Update(
            Guid id,
            [FromBody] UpdateTechnicianRequest request,
            CancellationToken ct)
        {
            var updated = await technicianService.UpdateAsync(id, request, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPatch("{id:guid}/status")]
        public async Task<ActionResult<TechnicianResponse>> UpdateStatus(
            Guid id,
            [FromBody] UpdateTechnicianStatusRequest request,
            CancellationToken ct)
        {
            var updated = await technicianService.UpdateStatusAsync(id, request.Status, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        //[Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            //Output Cache using IOutputCache interface injected into the controller constructor. This is used to evict the cache for the technicians when a technician is deleted.
            //await outputCache.EvictByTagAsync(ServiceExtensions.TechniciansCacheTag, ct);
            return await technicianService.DeleteAsync(id, ct) ? NoContent() : NotFound();
        }
    }
}
