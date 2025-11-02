using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductInventoryApi.Data;
using ProductInventoryApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// DB (SQLite)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Controllers
builder.Services.AddControllers();

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        // Get the first error message from the ModelState
        var firstError = context.ModelState
            .Values
            .SelectMany(v => v.Errors)
            .Select(err => string.IsNullOrWhiteSpace(err.ErrorMessage)
                           ? "Invalid input."
                           : err.ErrorMessage)
            .FirstOrDefault() ?? "Invalid input.";

        var response = new
        {
            message = firstError
        };

        // Return 200 OK instead of 400
        return new OkObjectResult(response);
    };
});



// Build and run the app
var app = builder.Build();

// Ensure DB exists
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseHttpsRedirection();

app.UseMiddleware<ErrorHandlingMiddleware>(); // global error handler

app.MapControllers();
app.Run();
