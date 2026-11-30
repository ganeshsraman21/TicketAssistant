using TicketAssistant.Api;

namespace TicketAssistant.Tests;

public class PolicyStoreTests
{
    [Fact]
    public void Cosine_similarity_is_1_for_vectors_pointing_the_same_way()
    {
        float[] a = [1, 2, 3];
        float[] b = [2, 4, 6];   // same direction, just longer

        Assert.Equal(1.0, PolicyStore.CosineSimilarity(a, b), precision: 5);
    }

    [Fact]
    public void Cosine_similarity_is_0_for_unrelated_vectors()
    {
        float[] a = [1, 0];
        float[] b = [0, 1];      // at right angles: nothing in common

        Assert.Equal(0.0, PolicyStore.CosineSimilarity(a, b), precision: 5);
    }
}