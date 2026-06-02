using Chatbot.Backend.Models;
using Chatbot.Backend.Services;
using ChatBot.Backend;
using ChatBot.Backend.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AzureOpenAiOptions>(builder.Configuration.GetSection("AzureOpenAI"));
builder.Services.Configure<CognitiveSearchOptions>(builder.Configuration.GetSection("CognitiveSearch"));

builder.Services.AddSingleton<OpenAiService>();
builder.Services.AddSingleton<SearchService>();
// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
var azCfg = builder.Configuration.GetSection("AzureOpenAI");
var azEndpoint = azCfg["Endpoint"] ?? "(none)";
var azKey = azCfg["ApiKey"];
var maskedKey = string.IsNullOrEmpty(azKey) ? "(missing)" : azKey.Substring(0, Math.Min(8, azKey.Length)) + "...";
app.Logger.LogInformation("AzureOpenAI Endpoint: {Endpoint}", azEndpoint);
app.Logger.LogInformation("AzureOpenAI ApiKey: {KeyPresent}", maskedKey);

// Configure the HTTP request pipeline.

    app.UseSwagger();
    app.UseSwaggerUI();
app.MapGet("api/health", () => Results.Ok(new { status = "Ok" }));
app.MapPost("/api/ingest", async (SearchService searchService) =>
{
    var candidates = new[]
    {
        Path.Combine(Directory.GetCurrentDirectory(), "knowledge"),
        Path.Combine(AppContext.BaseDirectory, "..", "..", "knowledge"),
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "knowledge"),
        Path.Combine(AppContext.BaseDirectory, "knowledge")
    };
    string? knowledgePath = null;
    foreach (var path in candidates)
    {
        var full = Path.GetFullPath(path);
        if (Directory.Exists(full)) { knowledgePath = full; break; }
    }
    if (knowledgePath == null)
    {
        return Results.BadRequest(new { error = "Knowledge folder not found. Create a folder 'knowledge' at repo root with markdown files." });
    }
    var result=await searchService.IngestFolderAsync(knowledgePath);
    return Results.Ok(result);
});
app.MapPost("/api/chat", async (ChatRequest req, OpenAiService openAi, SearchService searchService) =>
{
    if(string.IsNullOrWhiteSpace(req.Message)) return Results.BadRequest(new { error = "Message is required" });
    var topDocs=await searchService.SearchAsync(req.Message, req.TopK ?? 3);
    string completion;
    List<Source> sources= new List<Source>();

    if(topDocs==null || topDocs.Count==0)
    {
        completion = await openAi.GenerateCompletionAsync(req.Message);
        var responseNoSources=new ChatResponse(completion, sources);
        return Results.Ok(responseNoSources);
    }
    var prompt = PromptBuilder.BuildPrompt(req.Message, topDocs);
    completion = await openAi.GenerateCompletionAsync(prompt);
    sources=topDocs.Select(d=>new Source(d.Id,d.Source,d.Text.Substring(0, Math.Min(400, d.Text.Length)))).ToList();
    var response = new ChatResponse(completion, sources); 
    return Results.Ok(response);
});


app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast")
.WithOpenApi();

app.Run();

namespace ChatBot.Backend.Models
{
    public record ChatRequest(string Message, int? TopK);
    public record ChatResponse(string Response, List<Source> Sources);
    public record Source(string Id, string SourceName, string TextSnippet);
}

namespace ChatBot.Backend
{
    internal static class PromptBuilder
    {
        public static string BuildPrompt(string userMessage, IEnumerable<SearchResultItem> docs)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Eres un asistente que responde con precisión usando el contexto provisto. Si la respuesta no puede ser respondida con el contexto, di que no hay suficiente información.");
            sb.AppendLine();
            sb.AppendLine("Contexto:");
            int i = 1;
            foreach (var d in docs)
            {
                sb.AppendLine($"[Source {i} - {d.Source}]\n{d.Text}\n");
                i++;
            }
            sb.AppendLine("Instrucción: Responde brevemente en español al usuario. Si usas información de las fuentes, indícalas entre corchetes.\n");
            sb.AppendLine("Usuario: " + userMessage);

            return sb.ToString();
        }
    }
}

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
