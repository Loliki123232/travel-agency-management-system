
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Data.Repositories;

public class PaymentMethodRepository : IPaymentMethodRepository
{
    private readonly TourDbContext _context;

    public PaymentMethodRepository(TourDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<PaymentMethod>> GetByCustomerIdAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PaymentMethods
            .AsNoTracking()
            .Where(payment => payment.CustomerId == customerId)
            .OrderBy(payment => payment.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PaymentMethod?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _context.PaymentMethods
            .AsNoTracking()
            .FirstOrDefaultAsync(
                payment => payment.Id == id,
                cancellationToken);
    }

    public async Task AddAsync(
        PaymentMethod paymentMethod,
        CancellationToken cancellationToken = default)
    {
        await _context.PaymentMethods.AddAsync(
            paymentMethod,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var paymentMethod = await _context.PaymentMethods
            .FirstOrDefaultAsync(
                payment => payment.Id == id,
                cancellationToken);

        if (paymentMethod is null)
        {
            return;
        }

        _context.PaymentMethods.Remove(paymentMethod);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
