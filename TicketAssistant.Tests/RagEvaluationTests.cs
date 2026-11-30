using OllamaSharp;
using TicketAssistant.Api;

namespace TicketAssistant.Tests;

[Trait("Category", "Evaluation")]
public class RagEvaluationTests
{
    private static readonly Uri Ollama = new("http://localhost:11434");

    // Builds the real library from the API project's Policies folder
    private static async Task<PolicyStore> LoadStoreAsync()
    {
        var store = new PolicyStore(new OllamaApiClient(Ollama, "nomic-embed-text"));
        var folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "TicketAssistant.Api", "Policies");
        await store.LoadAsync(folder, CancellationToken.None);
        return store;
    }

    // Retrieval hit rate: is the right policy file in the top 3?
    [Theory]
    [InlineData("My dad passed away", "compassionate-leave.txt")]
    [InlineData("I cannot log in", "it-support.txt")]
    [InlineData("When do I get paid?", "payroll.txt")]
    [InlineData("Can my partner join the health plan?", "benefits.txt")]
    public async Task Retrieval_finds_the_right_policy_in_the_top_3(string question, string expectedFile)
    {
        var store = await LoadStoreAsync();

        var results = await store.SearchAsync(question, top: 3, CancellationToken.None);

        Assert.Contains(results, r => r.Chunk.Source == expectedFile);
    }

    // Hallucination test: the answer isn't in the policies, so it must say so
    [Fact]
    public async Task Answerer_says_so_when_the_policies_do_not_contain_the_answer()
    {
        var store = await LoadStoreAsync();
        var answerer = new PolicyAnswerer(new OllamaApiClient(Ollama, "llama3.2"), store);

        var result = await answerer.AskAsync("Can I park my car at the office?", CancellationToken.None);

        Assert.Equal(PolicyAnswerer.NotFound, result.Answer);
    }
}