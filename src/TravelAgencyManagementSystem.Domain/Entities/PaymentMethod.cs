namespace TravelAgencyManagementSystem.Domain.Entities;

public class PaymentMethod
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public string CardHolder { get; set; } = string.Empty;

    public string MaskedCardNumber { get; set; } = string.Empty;

    public string ExpiryDate { get; set; } = string.Empty;
}