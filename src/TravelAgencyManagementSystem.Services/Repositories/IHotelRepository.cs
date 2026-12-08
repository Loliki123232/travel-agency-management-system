using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Services.Interfaces.Repositories;

public interface IHotelRepository
{
    Task<IReadOnlyList<Hotel>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<Hotel?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Hotel?> GetWithServicesAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Hotel hotel,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Hotel hotel,
        CancellationToken cancellationToken = default);

    Task SaveServiceAsync(HotelService service, bool isNew, CancellationToken cancellationToken = default);
    Task DeleteServiceAsync(Guid hotelId, Guid serviceId, CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}