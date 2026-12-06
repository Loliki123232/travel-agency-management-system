namespace TravelAgencyManagementSystem.Contracts.DTOs;

public record UpdateClientRequest(
    int Id,
    string FirstName,
    string LastName,
    string MiddleName,
    string Phone
);