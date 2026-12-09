namespace TravelAgencyManagementSystem.Domain.Entities;

public class Customer
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string PassportNumber { get; set; } = string.Empty;

    public string? PasswordResetHash { get; set; }
    public DateTime? PasswordResetExpiresUtc { get; set; }
    public DateTime? PasswordResetRequestedUtc { get; set; }
    public int PasswordResetAttempts { get; set; }

    public bool IsAdmin { get; set; }

    public bool HasBookingDetails => HasRequiredBookingDetails(FirstName, LastName, Phone, PassportNumber);

    public static bool HasRequiredBookingDetails(string? firstName, string? lastName, string? phone, string? passportNumber) =>
        InputValidation.IsPersonName(firstName) && InputValidation.IsPersonName(lastName) &&
        InputValidation.IsPhone(phone) && InputValidation.IsPassportNumber(passportNumber);
}