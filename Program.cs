using IncidentTracker.Data;
using IncidentTracker.DTOs;
using IncidentTracker.Models;
using IncidentTracker.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Incident Tracker API", Version = "v1" });
});
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=incidents.db"));
builder.Services.AddScoped<CsvImportService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

// Read incidents_export.csv
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    var importer = scope.ServiceProvider.GetRequiredService<CsvImportService>();
    await importer.ImportAsync("Data/incidents_export.csv");
}
catch (Exception ex)
{
    Console.WriteLine($"Seeding failed: {ex.Message}");
}

/**
 * API Endpoints
 */

var incidents = app.MapGroup("/api/incidents");

// GET /api/incidents
incidents.MapGet("/", async (
    AppDbContext db,
    [FromQuery] IncidentStatus? status,
    [FromQuery] IncidentCategory? category,
    [FromQuery] string? crew,
    [FromQuery] DateTime? from,
    [FromQuery] DateTime? to) =>
{
    var q = db.Incidents.AsQueryable();
    if (status.HasValue) q = q.Where(i => i.Status == status);
    if (category.HasValue) q = q.Where(i => i.Category == category);
    if (crew != null) q = q.Where(i => i.AssignedCrew == crew.ToUpper());
    if (from.HasValue) q = q.Where(i => i.OccurredAt >= from);
    if (to.HasValue) q = q.Where(i => i.OccurredAt <= to);

    return Results.Ok(await q.OrderByDescending(i => i.OccurredAt).ToListAsync());
})
.WithSummary("List and filter incidents")
.WithDescription("Filter by status, category, assigned crew, and/or date range.");

// GET /api/incidents/{id}
incidents.MapGet("/{id:int}", async (int id, AppDbContext db) =>
    await db.Incidents.FindAsync(id) is { } incident
        ? Results.Ok(incident)
        : Results.NotFound())
.WithSummary("Get a single incident by ID");

// POST /api/incidents
incidents.MapPost("/", async (CreateIncidentRequest req, AppDbContext db) =>
{
    var incident = new Incident
    {
        Title = req.Title,
        Category = req.Category,
        Status = IncidentStatus.Active,
        OccurredAt = req.OccurredAt ?? DateTime.UtcNow,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
    };
    db.Incidents.Add(incident);
    await db.SaveChangesAsync();
    return Results.Created($"/api/incidents/{incident.Id}", incident);
})
.WithSummary("Log a new incident");

// PATCH /api/incidents/{id}/status
incidents.MapPatch("/{id:int}/status", async (int id, UpdateStatusRequest req, AppDbContext db) =>
{
    var incident = await db.Incidents.FindAsync(id);
    if (incident is null) return Results.NotFound();
    if (!IsValidTransition(incident.Status, req.Status))
        return Results.BadRequest($"Cannot transition from {incident.Status} to {req.Status}.");

    incident.Status = req.Status;
    incident.AssignedCrew ??= req.AssignedCrew;
    incident.UpdatedAt = DateTime.UtcNow;

    if (req.Status == IncidentStatus.Resolved && req.ResponseMinutes.HasValue)
        incident.ResponseMinutes = req.ResponseMinutes;

    await db.SaveChangesAsync();
    return Results.Ok(incident);
})
.WithSummary("Advance incident status")
.WithDescription("Allowed transitions: Active→InProgress, Active→Resolved, InProgress→Resolved, Resolved→Closed.");

static bool IsValidTransition(IncidentStatus from, IncidentStatus to) => (from, to) switch
{
    (IncidentStatus.Active, IncidentStatus.InProgress) => true,
    (IncidentStatus.Active, IncidentStatus.Resolved) => true,
    (IncidentStatus.InProgress, IncidentStatus.Resolved) => true,
    (IncidentStatus.Resolved, IncidentStatus.Closed) => true,
    _ => false
};

app.Run();
