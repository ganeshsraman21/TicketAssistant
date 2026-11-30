using Microsoft.Extensions.AI;
using OllamaSharp;
using TicketAssistant.Api;

var builder = WebApplication.CreateBuilder(args);

// Plug Ollama into the IChatClient socket. Swap this line for Azure OpenAI in production.
builder.Services.AddChatClient(new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2"));
builder.Services.AddScoped<ITicketClassifier, TicketClassifier>();

var app = builder.Build();

app.MapPost("/tickets/classify", async (ClassifyRequest request, ITicketClassifier classifier, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > 2000)
        return Results.BadRequest("Ticket text must be between 1 and 2,000 characters.");

    return Results.Ok(await classifier.ClassifyAsync(request.Text, ct));
});

app.Run();