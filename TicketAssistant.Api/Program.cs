using Microsoft.Extensions.AI;
using OllamaSharp;
using TicketAssistant.Api;

var builder = WebApplication.CreateBuilder(args);

var ollamaUri = new Uri("http://localhost:11434");

// Chat model: the "intern" that reads and writes
builder.Services.AddChatClient(new OllamaApiClient(ollamaUri, "llama3.2"));

// Embedding model: turns text into vectors for the meaning map
builder.Services.AddEmbeddingGenerator(new OllamaApiClient(ollamaUri, "nomic-embed-text"));

builder.Services.AddScoped<ITicketClassifier, TicketClassifier>();
builder.Services.AddSingleton<PolicyStore>();
builder.Services.AddScoped<IPolicyAnswerer, PolicyAnswerer>();

var app = builder.Build();

// Build the library once at startup: chunk and embed every policy
var policyStore = app.Services.GetRequiredService<PolicyStore>();
await policyStore.LoadAsync(Path.Combine(app.Environment.ContentRootPath, "Policies"), CancellationToken.None);
app.Logger.LogInformation("Loaded {Count} policy chunks", policyStore.Count);

app.MapPost("/tickets/classify", async (ClassifyRequest request, ITicketClassifier classifier, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > 2000)
        return Results.BadRequest("Ticket text must be between 1 and 2,000 characters.");

    return Results.Ok(await classifier.ClassifyAsync(request.Text, ct));
});

// RAG: answer a policy question from the documents, with citations
app.MapPost("/policies/ask", async (AskRequest request, IPolicyAnswerer answerer, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 500)
        return Results.BadRequest("The question must be between 1 and 500 characters.");

    return Results.Ok(await answerer.AskAsync(request.Question, ct));
});

// Temporary: shows what vector search finds for a question
app.MapGet("/policies/search", async (string q, PolicyStore store, CancellationToken ct) =>
{
    var results = await store.SearchAsync(q, top: 3, ct);
    return results.Select(r => new { r.Chunk.Source, r.Chunk.Text, Score = Math.Round(r.Score, 3) });
});

app.Run();