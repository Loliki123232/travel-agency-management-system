namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record PasswordChangeRequest(string CurrentPassword, string Password, string Confirmation);
public record PasswordResetRequest(string Email, string Code, string Password, string Confirmation);
public record EmailRequest(string Email);
public record ProfileRequest(string FirstName, string LastName, string? MiddleName, string Phone, string PassportNumber);
public record RoleRequest(bool IsAdmin);
public record PaymentInput(string CardHolder, string LastFourDigits, string ExpiryDate);
public record BookingRequest(CreateTripRequest Trip, TripPriceQuote ConfirmedPrice);
public record TripStatusRequest(int Status, string? Reason);
