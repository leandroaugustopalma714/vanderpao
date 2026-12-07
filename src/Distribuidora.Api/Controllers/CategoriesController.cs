using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/categories")]
public sealed class CategoriesController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll([FromQuery] bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        if (!User.IsInRole("Admin")) activeOnly = true;
        var query = database.ProductGroups.AsNoTracking();
        if (activeOnly) query = query.Where(category => category.Active);
        return Ok(await query.OrderBy(category => category.Name)
            .Select(category => new CategoryDto(category.Id, category.Name, category.Active)).ToListAsync(cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDto>> Create(SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim();
        if (name is null || name.Length is < 2 or > 80) return BadRequest(new { message = "O nome deve ter entre 2 e 80 caracteres." });
        if (await database.ProductGroups.AnyAsync(category => category.Name.ToUpper() == name.ToUpper(), cancellationToken))
            return Conflict(new { message = "Essa categoria já existe." });
        var category = new ProductGroup { Name = name };
        database.ProductGroups.Add(category);
        await database.SaveChangesAsync(cancellationToken);
        return Ok(new CategoryDto(category.Id, category.Name, category.Active));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDto>> Update(int id, SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim();
        if (name is null || name.Length is < 2 or > 80) return BadRequest(new { message = "O nome deve ter entre 2 e 80 caracteres." });
        var category = await database.ProductGroups.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category is null) return NotFound();
        if (await database.ProductGroups.AnyAsync(item => item.Id != id && item.Name.ToUpper() == name.ToUpper(), cancellationToken))
            return Conflict(new { message = "Já existe uma categoria com esse nome." });
        category.Name = name;
        await database.SaveChangesAsync(cancellationToken);
        return Ok(new CategoryDto(category.Id, category.Name, category.Active));
    }

    [HttpPatch("{id:int}/active")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetActive(int id, SetCategoryActiveRequest request, CancellationToken cancellationToken)
    {
        var category = await database.ProductGroups.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category is null) return NotFound();
        category.Active = request.Active;
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public sealed record SetCategoryActiveRequest(bool Active);
