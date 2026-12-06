namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record ClientDto(
    int Id,
    string Email,
    string FirstName,
    string LastName,
    string MiddleName,
    string Phone,
    bool IsAdmin
);