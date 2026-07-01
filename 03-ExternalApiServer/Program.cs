using ModelContextProtocol.Server;

var builder = WebApplication.CreateBuilder(args);

// HTTP client for Open-Meteo API calls
builder.Services.AddHttpClient<ExternalApiServer.Tools.WeatherTools>(client =>
{
    client.BaseAddress = new Uri("https://api.open-meteo.com");
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Add("User-Agent", "UndergroundTrainings-MCP/1.0");
});

// MCP Server — HTTP (Streamable HTTP) transport
builder.Services
    .AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithToolsFromAssembly();

var app = builder.Build();

app.MapMcp("/mcp");

app.MapGet("/", () => Results.Ok(new
{
    Server = "03-ExternalApiServer",
    Description = "MCP over HTTP — Open-Meteo Weather API + CSV Report Tools",
    McpEndpoint = "/mcp",
    Version = "1.0.0"
}));

app.Run("http://localhost:3001");
