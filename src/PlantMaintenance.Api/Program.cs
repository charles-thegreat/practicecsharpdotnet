using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PlantMaintenance.Api.Data;
using PlantMaintenance.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var databaseProvider = builder.Services.AddAppDatabase(builder.Configuration);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IWorkOrderService, WorkOrderService>();
builder.Services.AddScoped<IEquipmentService, EquipmentService>();
builder.Services.AddSingleton<ITechnicianService, TechnicianService>();
builder.Services.AddScoped<IReportService, ReportService>();

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.Logger.LogInformation("Database provider: {Provider}", databaseProvider);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (app.Environment.IsDevelopment())
    {
        var count = app.Configuration.GetValue("Seed:WorkOrderCount", 150_000);
        await SeedData.EnsureSeededAsync(db, TimeProvider.System, count, app.Logger);
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseAuthorization();
app.MapControllers();

app.Run();
