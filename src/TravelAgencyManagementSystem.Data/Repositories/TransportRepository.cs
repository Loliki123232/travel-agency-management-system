
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Data.Repositories;

public class TransportRepository : ITransportRepository
{
    private readonly TourDbContext _context;

    public TransportRepository(TourDbContext context)
    {
        _context = context;
    }

    public async Task<Transport?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Transports
            .AsNoTracking()
            .FirstOrDefaultAsync(
                transport => transport.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Transport>> FindAsync(
        TransportType? type = null,
        string? departureCity = null,
        string? arrivalCity = null,
        DateTime? departureDate = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Transport> query = _context.Transports
            .AsNoTracking();

        if (type.HasValue)
        {
            query = query.Where(
                transport => transport.Type == type.Value);
        }

        if (!string.IsNullOrWhiteSpace(departureCity))
        {
            query = query.Where(
                transport => transport.DepartureCity == departureCity);
        }

        if (!string.IsNullOrWhiteSpace(arrivalCity))
        {
            query = query.Where(
                transport => transport.ArrivalCity == arrivalCity);
        }

        if (departureDate.HasValue)
        {
            var date = DateTime.SpecifyKind(
                departureDate.Value.Date,
                DateTimeKind.Utc);

            var nextDate = date.AddDays(1);

            query = query.Where(transport =>
                transport.DepartureDate >= date &&
                transport.DepartureDate < nextDate);
        }

        return await query
            .OrderBy(transport => transport.DepartureDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Transport transport,
        CancellationToken cancellationToken = default)
    {
        await _context.Transports.AddAsync(
            transport,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Transport transport,
        CancellationToken cancellationToken = default)
    {
        _context.Transports.Update(transport);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var transport = await _context.Transports
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        if (transport is null)
        {
            return;
        }

        _context.Transports.Remove(transport);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
