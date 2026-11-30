using Microsoft.Extensions.AI;
using Moq;
using TicketAssistant.Api;

namespace TicketAssistant.Tests;

public class ClassifierTests
{
    // Builds a fake IChatClient that always replies with the given text
    private static IChatClient FakeAi(string reply)
    {
        var chat = new Mock<IChatClient>();
        chat.Setup(c => c.GetResponseAsync(
                It.IsAny<IEnumerable<ChatMessage>>(),
                It.IsAny<ChatOptions?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatResponse(new ChatMessage(ChatRole.Assistant, reply)));
        return chat.Object;
    }

    [Fact]
    public void Validator_rejects_a_category_that_is_not_allowed()
    {
        var ai = new TicketCategory("Pizza", "Sounds tasty", 0.99);

        var result = TicketValidator.ToResponse(ai);

        Assert.Equal("Other", result.Category);
        Assert.True(result.NeedsHumanReview);
    }

    [Fact]
    public async Task Classifier_returns_the_category_when_the_ai_reply_is_valid()
    {
        var classifier = new TicketClassifier(
            FakeAi("""{"category":"Payroll","reason":"Wrong payslip","confidence":0.95}"""));

        var result = await classifier.ClassifyAsync("My payslip is wrong", CancellationToken.None);

        Assert.Equal("Payroll", result.Category);
        Assert.False(result.NeedsHumanReview);
    }

    [Fact]
    public async Task Classifier_flags_for_review_when_the_ai_reply_is_not_json()
    {
        var classifier = new TicketClassifier(FakeAi("Sure! I think this is about payroll 😊"));

        var result = await classifier.ClassifyAsync("My payslip is wrong", CancellationToken.None);

        Assert.Equal("Other", result.Category);
        Assert.True(result.NeedsHumanReview);
    }

    [Fact]
    public async Task Classifier_flags_for_review_when_confidence_is_low()
    {
        var classifier = new TicketClassifier(
            FakeAi("""{"category":"Benefits","reason":"Maybe benefits","confidence":0.4}"""));

        var result = await classifier.ClassifyAsync("Something about my plan", CancellationToken.None);

        Assert.True(result.NeedsHumanReview);
    }
}