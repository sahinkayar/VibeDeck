using VibeDeck.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Render injects PORT env var; bind to it when ASPNETCORE_URLS is not explicitly set.
var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{renderPort}");
}

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IRerollQuotaService, InMemoryRerollQuotaService>();
builder.Services.AddHttpClient<IGeminiMusicRecommender, GeminiMusicRecommender>();
builder.Services.AddHttpClient<IItunesSearchService, ItunesSearchService>();

var rawOrigins = builder.Configuration["CORS_ORIGINS"]
    ?? Environment.GetEnvironmentVariable("CORS_ORIGINS");

var allowedOrigins = string.IsNullOrWhiteSpace(rawOrigins)
    ? new[] { "http://localhost:5173", "http://127.0.0.1:5173" }
    : rawOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("FrontendPolicy");
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();

app.Run();
