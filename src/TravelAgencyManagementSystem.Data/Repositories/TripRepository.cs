
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Data.Repositories;

public class TripRepository : ITripRepository
{
    private readonly TourDbContext _context;

    public TripRepository(TourDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Trip>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Trips.AsNoTracking()
            .Include(trip => trip.History.OrderBy(change => change.Id))
            .Include(trip => trip.Transport)
            .Include(trip => trip.Hotel)
            .Include(trip => trip.SelectedServices).ThenInclude(selection => selection.HotelService)
            .OrderByDescending(trip => trip.DepartureDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<Trip?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .Include(trip => trip.History.OrderBy(change => change.Id))
            .Include(trip => trip.Transport)
            .Include(trip => trip.Hotel)
            .Include(trip => trip.SelectedServices)
                .ThenInclude(selection => selection.HotelService)
            .FirstOrDefaultAsync(
                trip => trip.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Trip>> GetByCustomerIdAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .Include(trip => trip.History.OrderBy(change => change.Id))
            .Include(trip => trip.Transport)
            .Include(trip => trip.Hotel)
            .Include(trip => trip.SelectedServices)
                .ThenInclude(selection => selection.HotelService)
            .Where(trip => trip.CustomerId == customerId)
            .OrderByDescending(trip => trip.DepartureDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Trip trip,
        CancellationToken cancellationToken = default)
    {
        await _context.Trips.AddAsync(
            trip,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }


    public async Task<bool> TryChangeStatusAsync(Guid id,
        TravelAgencyManagementSystem.Domain.Enums.TripStatus expected,
        TravelAgencyManagementSystem.Domain.Enums.TripStatus target, int actorId, string? reason,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var count = await _context.Trips.Where(t => t.Id == id && t.Status == expected)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.Status, target), cancellationToken);
        if (count != 1) return false;
        var change = new TripStatusChange
        {
            TripId = id,
            ActorId = actorId,
            PreviousStatus = expected,
            Status = target,
            ChangedAtUtc = DateTime.UtcNow,
            Reason = reason
        };
        _context.Add(change);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            _context.Entry(change).State = EntityState.Detached;
        }
        return true;
    }

    public async Task UpdateAsync(
        Trip trip,
        CancellationToken cancellationToken = default)
    {
        _context.Entry(trip).State = EntityState.Modified;

        await _context.SaveChangesAsync(cancellationToken);
    }

}
