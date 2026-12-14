
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Services.Services;

public class TripService : ITripService
{
    private readonly IClientRepository _clientRepository;
    private readonly ITransportRepository _transportRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly ITripRepository _tripRepository;
    private readonly IDistanceService _distanceService;
    private readonly ITransportPricingService _transportPricingService;
    private readonly IHotelPricingService _hotelPricingService;

    public TripService(
        IClientRepository clientRepository,
        ITransportRepository transportRepository,
        IHotelRepository hotelRepository,
        ITripRepository tripRepository,
        IDistanceService distanceService,
        ITransportPricingService transportPricingService,
        IHotelPricingService hotelPricingService)
    {
        _clientRepository = clientRepository;
        _transportRepository = transportRepository;
        _hotelRepository = hotelRepository;
        _tripRepository = tripRepository;
        _distanceService = distanceService;
        _transportPricingService = transportPricingService;
        _hotelPricingService = hotelPricingService;
    }

    public Task<OperationResult> CreateAsync(CreateTripRequest request,
        CancellationToken cancellationToken = default) =>
        CreateAsync(request, _ => true, cancellationToken);

    public async Task<TripQuoteResult> QuoteAsync(CreateTripRequest request, CancellationToken cancellationToken = default)
    {
        TripPriceQuote? price = null;
        var result = await CreateAsync(request, quote =>
        {
            price = quote;
            return false;
        }, cancellationToken);
        return new TripQuoteResult(price, price is null ? result.ErrorCode : null);
    }

    public async Task<OperationResult> CreateAsync(CreateTripRequest request,
        Func<TripPriceQuote, bool> confirmQuote, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(confirmQuote);
        ArgumentNullException.ThrowIfNull(request);

        // 1. Проверяем корректность входных данных.

        if (request.ClientId <= 0)
            return new OperationResult(false, "INVALID_CLIENT_ID");

        if (request.FlightId == Guid.Empty)
            return new OperationResult(false, "INVALID_TRANSPORT_ID");

        if (request.HotelId == Guid.Empty)
            return new OperationResult(false, "INVALID_HOTEL_ID");

        if (request.Nights <= 0 || request.Nights > 60)
            return new OperationResult(false, "INVALID_NIGHTS");

        if (request.DepartureDate.Date < DateTime.UtcNow.Date)
            return new OperationResult(false, "INVALID_DEPARTURE_DATE");

        if (request.SelectedServiceIds is null)
            return new OperationResult(false, "INVALID_HOTEL_SERVICES");

        // 2. Проверяем тип транспорта.

        if (!Enum.TryParse<TransportType>(
                request.TransportType?.Trim(),
                true,
                out var requestedTransportType)
            || !Enum.IsDefined(requestedTransportType))
        {
            return new OperationResult(false, "INVALID_TRANSPORT_TYPE");
        }

        // 3. Проверяем существование клиента.

        var customer = await _clientRepository.GetByIdAsync(
            request.ClientId,
            cancellationToken);

        if (customer is null)
            return new OperationResult(false, "CLIENT_NOT_FOUND");
        if (!customer.HasBookingDetails)
            return new(false, "PROFILE_INCOMPLETE");

        // 4. Получаем выбранный транспорт.

        var transport = await _transportRepository.GetByIdAsync(
            request.FlightId,
            cancellationToken);

        if (transport is null)
            return new OperationResult(false, "TRANSPORT_NOT_FOUND");

        if (transport.DepartureDate <= DateTime.UtcNow || transport.ArrivalDate <= transport.DepartureDate)
            return new(false, "TRANSPORT_UNAVAILABLE");

        if (transport.Type != requestedTransportType)
            return new OperationResult(false, "TRANSPORT_TYPE_MISMATCH");

        // 5. Проверяем города и дату отправления.

        var fromCity = request.FromCity?.Trim();
        var toCity = request.ToCity?.Trim();

        if (string.IsNullOrWhiteSpace(fromCity)
            || string.IsNullOrWhiteSpace(toCity))
        {
            return new OperationResult(false, "INVALID_ROUTE");
        }

        if (!string.Equals(
                fromCity,
                transport.DepartureCity,
                StringComparison.OrdinalIgnoreCase)
            || !string.Equals(
                toCity,
                transport.ArrivalCity,
                StringComparison.OrdinalIgnoreCase))
        {
            return new OperationResult(false, "TRANSPORT_ROUTE_MISMATCH");
        }

        if (request.DepartureDate.Date != transport.DepartureDate.Date)
            return new OperationResult(false, "DEPARTURE_DATE_MISMATCH");

        // 6. Получаем отель вместе с его услугами.

        var hotel = await _hotelRepository.GetWithServicesAsync(
            request.HotelId,
            cancellationToken);

        if (hotel is null)
            return new OperationResult(false, "HOTEL_NOT_FOUND");

        if (!string.Equals(hotel.City?.Trim(), transport.ArrivalCity.Trim(), StringComparison.OrdinalIgnoreCase))
            return new(false, "HOTEL_CITY_MISMATCH");

        // 7. Проверяем выбранные услуги отеля.

        var requestedServiceIds = request.SelectedServiceIds;

        if (requestedServiceIds.Any(id => id == Guid.Empty))
            return new OperationResult(false, "INVALID_HOTEL_SERVICES");

        if (requestedServiceIds.Count != requestedServiceIds.Distinct().Count())
            return new OperationResult(false, "DUPLICATE_HOTEL_SERVICES");

        var selectedServices = hotel.Services
            .Where(service => requestedServiceIds.Contains(service.Id))
            .ToList();

        if (selectedServices.Count != requestedServiceIds.Count)
            return new OperationResult(false, "HOTEL_SERVICE_NOT_FOUND");

        // 8. Рассчитываем расстояние между городами.

        var useRoadNetwork = transport.Type == TransportType.Bus;
        var distanceResult = transport.RouteDistanceKm is { } catalogDistance
            ? new CalculateDistanceResult(true, catalogDistance, null)
            : await _distanceService.GetDistanceKmAsync(
                new CalculateDistanceRequest(transport.DepartureCity, transport.ArrivalCity, useRoadNetwork),
                cancellationToken);

        if (!distanceResult.Success
            || distanceResult.DistanceKm is null
            || !double.IsFinite(distanceResult.DistanceKm.Value)
            || distanceResult.DistanceKm.Value <= 0)
        {
            return new OperationResult(
                false,
                distanceResult.ErrorCode ?? "DISTANCE_CALCULATION_FAILED");
        }

        // 9. Рассчитываем стоимость транспорта и отеля.

        if (transport.PricePerKilometer <= 0)
            return new(false, "INVALID_TRANSPORT_RATE");
        var transportPrice = _transportPricingService.CalculateAtRate(
            transport.PricePerKilometer,
            distanceResult.DistanceKm.Value);

        var hotelPrice = _hotelPricingService.CalculateTotal(
            hotel,
            request.Nights,
            selectedServices);

        var servicesPrice = selectedServices.Sum(service => service.CalculatePrice(request.Nights));
        var quote = new TripPriceQuote(request.Nights, transportPrice, hotelPrice - servicesPrice, servicesPrice,
            IsTransportDistanceEstimated: transport.RouteDistanceKm is null && !useRoadNetwork);
        if (!confirmQuote(quote))
            return new(false, "BOOKING_NOT_CONFIRMED");

        // 10. Создаём поездку.

        var trip = new Trip
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            HotelId = hotel.Id,
            TransportId = transport.Id,

            TransportType = transport.Type,

            FromCity = transport.DepartureCity,
            ToCity = transport.ArrivalCity,

            TransportPrice = transportPrice,
            HotelPrice = hotelPrice,
            TotalPrice = quote.Total,

            DepartureDate = transport.DepartureDate,
            CheckInDate = DateOnly.FromDateTime(transport.ArrivalDate),
            Nights = request.Nights,

            Status = TripStatus.Draft,

            SelectedServices = selectedServices
                .Select(service => new TripHotelService
                {
                    TripId = Guid.Empty,
                    HotelServiceId = service.Id,
                    PriceAtBooking = service.CalculatePrice(request.Nights)
                })
                .ToList()
        };

        // После создания идентификатора поездки
        // устанавливаем его во всех выбранных услугах.

        foreach (var selectedService in trip.SelectedServices)
            selectedService.TripId = trip.Id;

        // 11. Сохраняем поездку.

        trip.History.Add(new TripStatusChange
        {
            ActorId = trip.CustomerId,
            Status = trip.Status,
            ChangedAtUtc = DateTime.UtcNow
        });

        await _tripRepository.AddAsync(
            trip,
            cancellationToken);

        return new OperationResult(true, null);
    }

    public Task<OperationResult> CancelAsync(Guid tripId, int actorId,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(tripId, actorId, TripStatus.Cancelled, cancellationToken);

    public Task<OperationResult> ChangeStatusAsync(Guid tripId, int actorId,
        TripStatus target, CancellationToken cancellationToken = default, string? reason = null) =>
        ChangeStatusCoreAsync(tripId, actorId, target, reason, reversePayment: false, cancellationToken);

    public Task<OperationResult> ReversePaymentAsync(Guid tripId, int actorId, CancellationToken cancellationToken = default) =>
        ChangeStatusCoreAsync(tripId, actorId, TripStatus.Confirmed, "Отмена отметки об оплате администратором.", reversePayment: true, cancellationToken);

    private async Task<OperationResult> ChangeStatusCoreAsync(Guid tripId, int actorId,
        TripStatus target, string? reason, bool reversePayment, CancellationToken cancellationToken)
    {
        if (tripId == Guid.Empty) return new(false, "INVALID_TRIP_ID");
        var actor = await _clientRepository.GetByIdAsync(actorId, cancellationToken);
        if (actor is null) return new(false, "ACCESS_DENIED");
        var trip = await _tripRepository.GetByIdAsync(tripId, cancellationToken);
        if (trip is null) return new(false, "TRIP_NOT_FOUND");
        if (!actor.IsAdmin && trip.CustomerId != actor.Id)
            return new(false, "ACCESS_DENIED");
        if (target == TripStatus.PaymentPending && trip.CustomerId != actor.Id)
            return new(false, "ACCESS_DENIED");
        if (target is (TripStatus.Confirmed or TripStatus.Rejected or TripStatus.Paid) && !actor.IsAdmin)
            return new(false, "ACCESS_DENIED");
        if (reversePayment ? trip.Status != TripStatus.Paid : !TripStatusRules.CanTransition(trip.Status, target))
            return new(false, target == TripStatus.Cancelled
                ? "TRIP_CANNOT_BE_CANCELLED" : "INVALID_STATUS_TRANSITION");
        if (target is TripStatus.PaymentPending or TripStatus.Paid)
        {
            var customer = actor.Id == trip.CustomerId
                ? actor : await _clientRepository.GetByIdAsync(trip.CustomerId, cancellationToken);
            if (customer?.HasBookingDetails != true)
                return new(false, "PROFILE_INCOMPLETE");
        }

        reason = reason?.Trim();
        if (target == TripStatus.Rejected && string.IsNullOrWhiteSpace(reason))
            return new(false, "REJECTION_REASON_REQUIRED");
        if (reason?.Length > 500)
            return new(false, "REASON_TOO_LONG");
        var previous = trip.Status;
        if (!await _tripRepository.TryChangeStatusAsync(trip.Id, previous, target, actor.Id, reason, cancellationToken))
            return new(false, "STATUS_CONFLICT");
        trip.Status = target;
        return new(true, null);
    }
}
