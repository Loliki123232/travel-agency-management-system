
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

    public async Task<OperationResult> CreateAsync(
        CreateTripRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // 1. Проверяем корректность входных данных.

        if (request.ClientId <= 0)
            return new OperationResult(false, "INVALID_CLIENT_ID");

        if (request.FlightId == Guid.Empty)
            return new OperationResult(false, "INVALID_TRANSPORT_ID");

        if (request.HotelId == Guid.Empty)
            return new OperationResult(false, "INVALID_HOTEL_ID");

        if (request.Nights <= 0)
            return new OperationResult(false, "INVALID_NIGHTS");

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

        // Пока расчёт расстояния поддерживает только автобусные маршруты.
        if (requestedTransportType != TransportType.Bus)
            return new OperationResult(false, "UNSUPPORTED_TRANSPORT_TYPE");

        // 3. Проверяем существование клиента.

        var customer = await _clientRepository.GetByIdAsync(
            request.ClientId,
            cancellationToken);

        if (customer is null)
            return new OperationResult(false, "CLIENT_NOT_FOUND");

        // 4. Получаем выбранный транспорт.

        var transport = await _transportRepository.GetByIdAsync(
            request.FlightId,
            cancellationToken);

        if (transport is null)
            return new OperationResult(false, "TRANSPORT_NOT_FOUND");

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

        var distanceResult = await _distanceService.GetDistanceKmAsync(
            new CalculateDistanceRequest(
                transport.DepartureCity,
                transport.ArrivalCity),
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

        var transportPrice = _transportPricingService.Calculate(
            transport.Type,
            distanceResult.DistanceKm.Value);

        var hotelPrice = _hotelPricingService.CalculateTotal(
            hotel,
            request.Nights,
            selectedServices);

        var totalPrice = transportPrice + hotelPrice;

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
            TotalPrice = totalPrice,

            DepartureDate = transport.DepartureDate,
            Nights = request.Nights,

            Status = TripStatus.Draft,

            SelectedServices = selectedServices
                .Select(service => new TripHotelService
                {
                    TripId = Guid.Empty,
                    HotelServiceId = service.Id,
                    PriceAtBooking = service.Price
                })
                .ToList()
        };

        // После создания идентификатора поездки
        // устанавливаем его во всех выбранных услугах.

        foreach (var selectedService in trip.SelectedServices)
            selectedService.TripId = trip.Id;

        // 11. Сохраняем поездку.

        await _tripRepository.AddAsync(
            trip,
            cancellationToken);

        return new OperationResult(true, null);
    }

    public async Task<OperationResult> CancelAsync(
        Guid tripId,
        CancellationToken cancellationToken = default)
    {
        if (tripId == Guid.Empty)
            return new OperationResult(false, "INVALID_TRIP_ID");

        // 1. Ищем поездку.

        var trip = await _tripRepository.GetByIdAsync(
            tripId,
            cancellationToken);

        if (trip is null)
            return new OperationResult(false, "TRIP_NOT_FOUND");

        // 2. Проверяем, можно ли отменить поездку.

        if (trip.Status is TripStatus.Paid or TripStatus.Cancelled)
            return new OperationResult(false, "TRIP_CANNOT_BE_CANCELLED");

        // 3. Меняем статус.

        trip.Status = TripStatus.Cancelled;

        // 4. Сохраняем изменения.

        await _tripRepository.UpdateAsync(
            trip,
            cancellationToken);

        return new OperationResult(true, null);
    }
}
