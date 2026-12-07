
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
