using Distribuidora.Api.Data;
using Distribuidora.Api.Entities;
using Distribuidora.Core.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace Distribuidora.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/products")]
public sealed class ProductsController(DistribuidoraDbContext database) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProductDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetAll(
        [FromQuery] bool activeOnly = true,
        [FromQuery] string validity = "all",
        [FromQuery] int days = 15,
        CancellationToken cancellationToken = default)
    {
        if (!User.IsInRole("Admin")) activeOnly = true;
        var query = database.Products.Include(product => product.Group).AsNoTracking();
        if (validity is not ("all" or "soon" or "expired"))
            return BadRequest(new { message = "O filtro de validade deve ser all, soon ou expired." });
        days = Math.Clamp(days, 1, 365);
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (validity == "expired") query = query.Where(product => product.ExpirationDate < today);
        if (validity == "soon") query = query.Where(product => product.ExpirationDate >= today && product.ExpirationDate <= today.AddDays(days));
        if (activeOnly)
        {
            query = query.Where(product => product.Active);
        }

        var ordered = validity == "all"
            ? query.OrderBy(product => product.Name)
            : query.OrderBy(product => product.ExpirationDate).ThenBy(product => product.Name);
        var products = await ordered
            .Select(product => new ProductDto(
                product.Id,
                product.Code,
                product.Name,
                product.Group == null ? null : product.Group.Name,
                product.Description,
                product.Unit,
                product.Price,
                product.AvailableStock,
                product.ExpirationDate,
                product.Active))
            .ToListAsync(cancellationToken);

        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await database.Products
            .Include(item => item.Group)
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id && (User.IsInRole("Admin") || item.Active), cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        return new ProductDto(product.Id, product.Code, product.Name, product.Group?.Name,
            product.Description, product.Unit, product.Price, product.AvailableStock, product.ExpirationDate, product.Active);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Create(
        SaveProductRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Unit))
        {
            return BadRequest(new { message = "Código, nome e unidade são obrigatórios." });
        }

        if (request.Price < 0 || request.AvailableStock < 0 || request.ExpirationDate == default)
        {
            return BadRequest(new { message = "Preço e estoque devem ser não negativos e a validade é obrigatória." });
        }

        var code = request.Code.Trim();
        if (await database.Products.AnyAsync(product => product.Code == code, cancellationToken))
        {
            return Conflict(new { message = "Já existe um produto com esse código." });
        }

        ProductGroup? group = null;
        if (!string.IsNullOrWhiteSpace(request.GroupName))
        {
            var groupName = request.GroupName.Trim();
            group = await database.ProductGroups.FirstOrDefaultAsync(item => item.Name == groupName, cancellationToken);
            if (group is { Active: false }) return BadRequest(new { message = "A categoria selecionada está inativa." });
            if (group is null)
            {
                group = new ProductGroup { Name = groupName };
                database.ProductGroups.Add(group);
            }
        }

        var product = new Product
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Group = group,
            Unit = request.Unit.Trim(),
            Price = decimal.Round(request.Price, 2),
            AvailableStock = request.AvailableStock,
            ExpirationDate = request.ExpirationDate,
            Active = true
        };

        database.Products.Add(product);
        await database.SaveChangesAsync(cancellationToken);

        var result = new ProductDto(product.Id, product.Code, product.Name, group?.Name,
            product.Description, product.Unit, product.Price, product.AvailableStock, product.ExpirationDate, product.Active);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ProductDto>> Update(
        int id, SaveProductRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Unit) || request.Price < 0 || request.AvailableStock < 0 || request.ExpirationDate == default)
        {
            return BadRequest(new { message = "Informe código, nome e unidade; preço e estoque devem ser não negativos." });
        }

        var product = await database.Products.Include(item => item.Group)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null) return NotFound();

        var code = request.Code.Trim();
        if (await database.Products.AnyAsync(item => item.Id != id && item.Code == code, cancellationToken))
            return Conflict(new { message = "Já existe outro produto com esse código." });

        ProductGroup? group = null;
        if (!string.IsNullOrWhiteSpace(request.GroupName))
        {
            var name = request.GroupName.Trim();
            group = await database.ProductGroups.FirstOrDefaultAsync(item => item.Name == name, cancellationToken);
            if (group is { Active: false }) return BadRequest(new { message = "A categoria selecionada está inativa." });
            if (group is null) { group = new ProductGroup { Name = name }; database.ProductGroups.Add(group); }
        }

        product.Code = code;
        product.Name = request.Name.Trim();
        product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        product.Group = group;
        product.Unit = request.Unit.Trim();
        product.Price = decimal.Round(request.Price, 2);
        product.AvailableStock = request.AvailableStock;
        product.ExpirationDate = request.ExpirationDate;
        await database.SaveChangesAsync(cancellationToken);
        return Ok(new ProductDto(product.Id, product.Code, product.Name, group?.Name,
            product.Description, product.Unit, product.Price, product.AvailableStock, product.ExpirationDate, product.Active));
    }

    [HttpPatch("{id:int}/active")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetActive(int id, [FromBody] SetProductActiveRequest request,
        CancellationToken cancellationToken)
    {
        var product = await database.Products.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null) return NotFound();
        product.Active = request.Active;
        await database.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public sealed record SetProductActiveRequest(bool Active);
