using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DentalClinic.API.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService) => _inventoryService = inventoryService;

    [HttpGet]
    public async Task<ActionResult<PagedResult<InventoryItemDto>>> GetAll(
        [FromQuery] PaginationParams pagination,
        [FromQuery] string? category,
        [FromQuery] bool? lowStockOnly,
        CancellationToken ct) =>
        Ok(await _inventoryService.GetAllAsync(pagination, category, lowStockOnly, ct));

    [HttpGet("low-stock")]
    public async Task<ActionResult<IReadOnlyList<InventoryItemDto>>> GetLowStock(CancellationToken ct) =>
        Ok(await _inventoryService.GetLowStockAsync(ct));

    [HttpGet("{id:guid}/transactions")]
    public async Task<ActionResult<IReadOnlyList<InventoryTransactionDto>>> GetTransactions(Guid id, CancellationToken ct) =>
        Ok(await _inventoryService.GetTransactionsAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<InventoryItemDto>> Create([FromBody] CreateInventoryItemRequestDto request, CancellationToken ct)
    {
        var created = await _inventoryService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/adjust")]
    public async Task<ActionResult<InventoryItemDto>> AdjustStock(Guid id, [FromBody] AdjustInventoryStockRequestDto request, CancellationToken ct) =>
        Ok(await _inventoryService.AdjustStockAsync(id, request, ct));
}
