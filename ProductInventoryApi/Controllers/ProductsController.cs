using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductInventoryApi.Data;
using ProductInventoryApi.Dtos;
using ProductInventoryApi.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;

namespace ProductInventoryApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProductsController(AppDbContext db) => _db = db;

    private IActionResult Success(object? data = null, string message = "Success")
    {
        return Ok(new { /*success = true,*/ message, data });
    }

    private IActionResult Failure(string message, object? data = null)
    {
        return Ok(new {message});
    }

    [HttpPost] // Create a new product
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        if (dto is null)
            return Failure("Request body is required.");

        if (string.IsNullOrWhiteSpace(dto.Name))
            return Failure("Product name is required.");

        if (dto.Price < 0)
            return Failure("Price cannot be negative.");

        if(dto.Price == 0)
            return Failure("Price must be greater than zero.");

        if (dto.StockQuantity < 0)
            return Failure("Stock quantity cannot be negative.");

        if (string.IsNullOrWhiteSpace(dto.Category))
            return Failure("Category is required.");

        var product = new Product
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            Category = dto.Category.Trim(),
            IsActive = true
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return Success(new { product }, "Product added successfully.");
    }

    [HttpGet] // Get all products
    public async Task<IActionResult> GetAll(
        [FromQuery] string? category,
        [FromQuery] string? sort,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool? lowStock = null)
    {
        // Validate pagination parameters
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        IQueryable<Product> query = _db.Products.AsNoTracking().Where(p => p.IsActive);

        // Search filter
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(s) ||
                                     (p.Description != null && p.Description.ToLower().Contains(s)) ||
                                     p.Category.ToLower().Contains(s));
        }

        // Filter by category
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category.ToLower() == category.Trim().ToLower());

        // Filter by low stock
        if (!lowStock.HasValue || lowStock == false)
        {
            return Ok(new { message = "Low stock is not selected." });
        }

        query = query.Where(p => p.StockQuantity <= 5);

        var lowStockProducts = await query.ToListAsync();

        if (!lowStockProducts.Any())
        {
            return Ok(new { message = "No low-stock products found." });
        }

        // Return low-stock products and their count
        return Ok(new
        {
            message = $"{lowStockProducts.Count} low-stock product(s).",
            products = lowStockProducts.Select(p => new { p.Id, p.Name, p.StockQuantity, p.Price, p.Category })
        });



        // Sorting
        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Id),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            _ => query.OrderBy(p => p.Id)
        };

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return Success(items, "Products retrieved successfully.");
    }

    [HttpPost("getById")] // Get product by ID
    public async Task<IActionResult> GetById([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("id", out var idElement))
            return Failure("Product ID is required.");

        if (!idElement.TryGetInt32(out int id))
            return Failure("Product ID must be an integer.");

        if (id <= 0)
            return Failure("Invalid product ID.");

        var product = await _db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

        if (product is null)
            return Failure("Product not found.");

        return Success(product, "Product retrieved successfully.");
    }


    [HttpPut("{id:int}")] // Update a product
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        if (id <= 0)
            return Failure("Invalid product ID.");

        if (dto is null)
            return Failure("Request body is required.");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null)
            return Failure("Product not found.");

        if (dto.Name != null && string.IsNullOrWhiteSpace(dto.Name))
            return Failure("Product name cannot be empty.");

        if (dto.Price.HasValue && dto.Price.Value < 0)
            return Failure("Price cannot be negative.");

        if (dto.Price == 0)
            return Failure("Price must be greater than zero.");

        if (dto.StockQuantity.HasValue && dto.StockQuantity.Value < 0)
            return Failure("Stock quantity cannot be negative.");

        if (dto.Category != null && string.IsNullOrWhiteSpace(dto.Category))
            return Failure("Category cannot be empty.");

        if (dto.Name is not null) product.Name = dto.Name.Trim();
        if (dto.Description is not null) product.Description = dto.Description.Trim();
        if (dto.Price.HasValue) product.Price = dto.Price.Value;
        if (dto.StockQuantity.HasValue) product.StockQuantity = dto.StockQuantity.Value;
        if (dto.Category is not null) product.Category = dto.Category.Trim();

        await _db.SaveChangesAsync();

        return Success(product, "Product updated successfully.");
    }

    [HttpDelete("{id:int}")] // Hard delete
    public async Task<IActionResult> HardDelete(int id)
    {
        if (id <= 0)
            return Failure("Invalid product ID.");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return Failure("Product not found.");

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        return Success(product, "Product deleted permanently.");
    }

    [HttpDelete("search")] // Soft delete by search
    public async Task<IActionResult> SoftDeleteBySearch([FromQuery] string search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return Failure("Search term is required.");

        var s = search.Trim().ToLower();
        var products = await _db.Products
            .Where(p => p.IsActive &&
                        (p.Name.ToLower().Contains(s) ||
                         (p.Description != null && p.Description.ToLower().Contains(s)) ||
                         p.Category.ToLower().Contains(s)))
            .ToListAsync();

        if (!products.Any())
            return Failure("No active products found matching the search term.");

        foreach (var product in products)
            product.IsActive = false;

        await _db.SaveChangesAsync();

        return Success(new
        {
            deletedProducts = products.Select(p => new { p.Id, p.Name, p.Category }),
            //count = products.Count
        }, $"{products.Count} product(s) deleted successfully.");
    }
}
