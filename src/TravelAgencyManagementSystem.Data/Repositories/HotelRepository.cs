
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Data.Repositories;

public class HotelRepository : IHotelRepository
{
    private readonly TourDbContext _context;

    public HotelRepository(TourDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Hotel>> GetAllAsync(
     CancellationToken cancellationToken = default)
    {
        return await _context.Hotels
            .AsNoTracking()
            .Include(hotel => hotel.Services)
            .OrderBy(hotel => hotel.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Hotel?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Hotels
            .AsNoTracking()
            .FirstOrDefaultAsync(
                hotel => hotel.Id == id,
                cancellationToken);
    }

    public async Task<Hotel?> GetWithServicesAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Hotels
            .AsNoTracking()
            .Include(hotel => hotel.Services)
            .FirstOrDefaultAsync(
                hotel => hotel.Id == id,
                cancellationToken);
    }

    public async Task AddAsync(
        Hotel hotel,
        CancellationToken cancellationToken = default)
    {
        await _context.Hotels.AddAsync(
            hotel,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Hotel hotel,
        CancellationToken cancellationToken = default)
    {
        _context.Hotels.Update(hotel);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveServiceAsync(HotelService service, bool isNew, CancellationToken cancellationToken = default)
    {
        if (isNew)
        {
            _context.HotelServices.Add(service);
            await _context.SaveChangesAsync(cancellationToken);
            return;
        }

        var count = await _context.HotelServices.Where(s => s.Id == service.Id && s.HotelId == service.HotelId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(s => s.Name, service.Name)
                .SetProperty(s => s.Category, service.Category)
                .SetProperty(s => s.Price, service.Price), cancellationToken);
        if (count != 1)
            throw new InvalidOperationException("Hotel service no longer exists.");
    }

    public async Task DeleteServiceAsync(Guid hotelId, Guid serviceId, CancellationToken cancellationToken = default)
    {
        await _context.HotelServices.Where(s => s.Id == serviceId && s.HotelId == hotelId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var hotel = await _context.Hotels
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        if (hotel is null)
        {
            return;
        }

        _context.Hotels.Remove(hotel);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
