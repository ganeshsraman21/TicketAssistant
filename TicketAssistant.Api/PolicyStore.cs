using Microsoft.Extensions.AI;

namespace TicketAssistant.Api;

// One "recipe card": a paragraph from a policy file, plus its position on the meaning map
public record PolicyChunk(string Source, string Text, ReadOnlyMemory<float> Vector);

// A chunk found by search, with how close it is to the question (1.0 = same meaning)
public record SearchResult(PolicyChunk Chunk, double Score);

public class PolicyStore(IEmbeddingGenerator<string, Embedding<float>> embedder)
{
    private readonly List<PolicyChunk> _chunks = [];

    public int Count => _chunks.Count;

    // Runs once at startup: read -> chunk -> embed -> store
    public async Task LoadAsync(string folder, CancellationToken ct)
    {
        foreach (var file in Directory.GetFiles(folder, "*.txt"))
        {
            var source = Path.GetFileName(file);
            var text = (await File.ReadAllTextAsync(file, ct)).Replace("\r\n", "\n");

            // Chunking: one paragraph = one chunk
            var paragraphs = text.Split("\n\n",
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var paragraph in paragraphs)
            {
                // Embedding: turn the paragraph into a vector
                var vector = await embedder.GenerateVectorAsync(paragraph, cancellationToken: ct);
                _chunks.Add(new PolicyChunk(source, paragraph, vector));
            }
        }
    }

    // Vector search: embed the question, score every chunk, return the closest ones
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string question, int top, CancellationToken ct)
    {
        var questionVector = await embedder.GenerateVectorAsync(question, cancellationToken: ct);

        return _chunks
            .Select(chunk => new SearchResult(chunk, CosineSimilarity(questionVector.Span, chunk.Vector.Span)))
            .OrderByDescending(result => result.Score)
            .Take(top)
            .ToList();
    }

    // How closely two vectors point in the same direction: 1 = same meaning, 0 = unrelated
    public static double CosineSimilarity(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double dot = 0, lengthA = 0, lengthB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            lengthA += a[i] * a[i];
            lengthB += b[i] * b[i];
        }
        return dot / (Math.Sqrt(lengthA) * Math.Sqrt(lengthB));
    }
}