namespace TicketSystem.Application.Common.Settings;

public class PaymentOptions
{
    public const string SectionName = "Payment";

    /// <summary>Probability (0..1) that a simulated payment succeeds.</summary>
    public double SuccessRate { get; set; } = 0.9;

    public int MinDelayMs { get; set; } = 200;
    public int MaxDelayMs { get; set; } = 900;
}
