namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record PaymentMethodDto(
    int Id,
    string CardNumberMasked,
    string ExpiresAt
);