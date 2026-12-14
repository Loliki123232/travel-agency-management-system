using TravelAgencyManagementSystem.Contracts.DTOs;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface ITripService
{
    Task<TripQuoteResult> QuoteAsync(CreateTripRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> CreateAsync(
        CreateTripRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> CreateAsync(CreateTripRequest request,
        Func<TripPriceQuote, bool> confirmQuote, CancellationToken cancellationToken = default);

    Task<OperationResult> ChangeStatusAsync(Guid tripId, int actorId,
        TravelAgencyManagementSystem.Domain.Enums.TripStatus target, CancellationToken cancellationToken = default, string? reason = null);

    Task<OperationResult> ReversePaymentAsync(Guid tripId, int actorId, CancellationToken cancellationToken = default);

    Task<OperationResult> CancelAsync(
        Guid tripId, int actorId,
        CancellationToken cancellationToken = default);
}