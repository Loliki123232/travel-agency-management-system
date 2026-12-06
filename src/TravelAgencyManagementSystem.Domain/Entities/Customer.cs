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

    public bool IsAdmin { get; set; }
}