namespace TicketAssistant.Api;

public record ClassifyRequest(string Text);

// What we ask the AI to return
public record TicketCategory(string Category, string Reason, double Confidence);

// What our API returns to the caller
public record ClassifyResponse(string Category, string Reason, bool NeedsHumanReview);