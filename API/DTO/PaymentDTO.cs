public record PaymentDTO
{
    public Guid CorrelationId { get; set; }
    public decimal Amount { get; set; }
    public DateTime? RequestedAt { get; set; }
}