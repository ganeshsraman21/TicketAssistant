using OllamaSharp;
using TicketAssistant.Api;

namespace TicketAssistant.Tests;

// Tagged so these slow, real-model tests can run separately from the fast unit tests
[Trait("Category", "Evaluation")]
public class GoldenDatasetTests
{
    // The answer key: tickets whose correct category a human has agreed
    private static readonly (string Ticket, string Expected)[] Golden =
    [
        ("My salary was paid late this month", "Payroll"),
        ("Wrong tax was taken from my payslip", "Payroll"),
        ("I want to book two weeks of annual leave in March", "Leave"),
        ("How many sick days do I have left?", "Leave"),
        ("Can I add my partner to the health insurance plan?", "Benefits"),
        ("When does the pension contribution start?", "Benefits"),
        ("My laptop will not connect to the VPN", "IT"),
        ("I forgot my password and I am locked out", "IT"),
        ("Where is the nearest coffee machine?", "Other"),
        ("Hi, I have a question", "Other"),
    ];

    [Fact]
    public async Task Classifier_meets_the_accuracy_bar_on_the_golden_dataset()
    {
        // The REAL model this time, not a fake
        var chat = new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2");
        var classifier = new TicketClassifier(chat);

        var misses = new List<string>();
        foreach (var (ticket, expected) in Golden)
        {
            var result = await classifier.ClassifyAsync(ticket, CancellationToken.None);
            if (result.Category != expected)
                misses.Add($"'{ticket}' -> {result.Category} (expected {expected})");
        }

        var accuracy = (double)(Golden.Length - misses.Count) / Golden.Length;

        Assert.True(accuracy >= 0.8,
            $"Accuracy {accuracy:P0} is below 80%. Misses: {string.Join("; ", misses)}");
    }
}