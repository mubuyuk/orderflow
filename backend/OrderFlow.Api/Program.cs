using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Data;
using OrderFlow.Api.Endpoints;
using OrderFlow.Api.Security;
using OrderFlow.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrderFlowDbContext>((services, options) =>
{
    var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("OrderFlow");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'ConnectionStrings:OrderFlow' is missing. See README.md for how to set it with User Secrets.");
    }

    options.UseNpgsql(connectionString);
});
builder.Services.AddOptions<RestaurantOptions>()
    .BindConfiguration(RestaurantOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<OrderService>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.AddOrderFlowSecurity();

var app = builder.Build();

// Never runs while the EF Core tools are inspecting the application.
if (!EF.IsDesignTime && app.Configuration.GetValue<bool>("Database:InitializeOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<OrderFlowDbContext>();
    await db.Database.MigrateAsync();
    await MenuSeeder.SyncFromFileAsync(db, Path.Combine(app.Environment.ContentRootPath, "menu.json"));
}

if (args.FirstOrDefault() == StaffAccountCommand.Name)
{
    return await StaffAccountCommand.RunAsync(app.Services, args);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// The published application serves the frontend from wwwroot. In development, Vite serves it instead.
// no-cache makes browsers revalidate, so they pick up a new version right after a deployment.
var frontendFiles = new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
};
app.UseDefaultFiles();
app.UseStaticFiles(frontendFiles);

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapPublicEndpoints();
app.MapAuthEndpoints();
app.MapAdminEndpoints();

// Only the staff page needs a route. A catch-all fallback would answer unknown API routes with HTML.
app.MapFallbackToFile("/admin", "index.html", frontendFiles);

await app.RunAsync();
return 0;
