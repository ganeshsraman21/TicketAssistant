namespace TicketAssistant.Api;

public static class TicketValidator
{
    public static readonly string[] Allowed = ["Payroll", "Leave", "Benefits", "IT", "Other"];

    public static ClassifyResponse ToResponse(TicketCategory? ai)
    {
        // Broken or invented output: route it to a human
        if (ai is null || !Allowed.Contains(ai.Category))
            return new("Other", "The AI output was invalid.", NeedsHumanReview: true);

        // Low confidence or "Other": a person should check it
        var needsReview = ai.Confidence < 0.7 || ai.Category == "Other";
        return new(ai.Category, ai.Reason, needsReview);
    }
}