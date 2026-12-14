
using Moq;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;
using TravelAgencyManagementSystem.Services.Services;

namespace TravelAgencyManagementSystem.UnitTests.Services;

public class TripServiceTests
{
    private readonly Mock<IClientRepository> _clientRepositoryMock = new();
    private readonly Mock<ITransportRepository> _transportRepositoryMock = new();
    private readonly Mock<IHotelRepository> _hotelRepositoryMock = new();
    private readonly Mock<ITripRepository> _tripRepositoryMock = new();
    private readonly Mock<IDistanceService> _distanceServiceMock = new();
    private readonly Mock<ITransportPricingService> _transportPricingServiceMock = new();
    private readonly Mock<IHotelPricingService> _hotelPricingServiceMock = new();

    private readonly TripService _tripService;

    private readonly Customer _customer;
    private readonly Transport _transport;
    private readonly Hotel _hotel;
    private readonly HotelService _hotelService;

    private readonly DateTime _departureDate =
        DateTime.UtcNow.Date.AddDays(10).AddHours(9);

    public TripServiceTests()
    {
        _customer = new Customer
        {
            Id = 7,
            Email = "customer@example.com",
            FirstName = "Анна", LastName = "Иванова", Phone = "+79162345678", PassportNumber = "1234567890"
        };

        _transport = new Transport
        {
            Id = Guid.NewGuid(),
            Type = TransportType.Bus,
            DepartureCity = "Berlin",
            ArrivalCity = "Prague",
            DepartureDate = _departureDate,
            ArrivalDate = _departureDate.AddHours(5),
            PricePerKilometer = 4m
        };

        _hotelService = new HotelService
        {
            Id = Guid.NewGuid(),
            Name = "Excursion",
            Category = HotelServiceCategory.Excursion,
            Price = 25m
        };

        _hotel = new Hotel
        {
            Id = Guid.NewGuid(),
            Name = "Test Hotel",
            City = "Prague",
            BasePricePerNight = 100m,
            Services = new List<HotelService>
            {
                _hotelService
            }
        };

        _clientRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                _customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(_customer);

        _transportRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                _transport.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transport);

        _hotelRepositoryMock
            .Setup(repository => repository.GetWithServicesAsync(
                _hotel.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(_hotel);

        _distanceServiceMock
            .Setup(service => service.GetDistanceKmAsync(
                It.IsAny<CalculateDistanceRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CalculateDistanceResult(
                true,
                120,
                null));

        _transportPricingServiceMock
            .Setup(service => service.CalculateAtRate(
                4m,
                120))
            .Returns(240m);

        _hotelPricingServiceMock
            .Setup(service => service.CalculateTotal(
                _hotel,
                2,
                It.IsAny<IEnumerable<HotelService>>()))
            .Returns(225m);

        _tripRepositoryMock
            .Setup(repository => repository.AddAsync(
                It.IsAny<Trip>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _tripService = new TripService(
            _clientRepositoryMock.Object,
            _transportRepositoryMock.Object,
            _hotelRepositoryMock.Object,
            _tripRepositoryMock.Object,
            _distanceServiceMock.Object,
            _transportPricingServiceMock.Object,
            _hotelPricingServiceMock.Object);
    }

    private CreateTripRequest CreateValidRequest()
    {
        return new CreateTripRequest
        {
            ClientId = _customer.Id,
            FlightId = _transport.Id,
            TransportType = "Bus",
            FromCity = "Berlin",
            ToCity = "Prague",
            DepartureDate = _departureDate,
            Nights = 2,
            HotelId = _hotel.Id,
            SelectedServiceIds = new[] { _hotelService.Id }
        };
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesTrip()
    {
        // Arrange
        Trip? savedTrip = null;

        _tripRepositoryMock
            .Setup(repository => repository.AddAsync(
                It.IsAny<Trip>(),
                It.IsAny<CancellationToken>()))
            .Callback<Trip, CancellationToken>(
                (trip, _) => savedTrip = trip)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _tripService.CreateAsync(CreateValidRequest());

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.ErrorCode);

        Assert.NotNull(savedTrip);
        Assert.Equal(_customer.Id, savedTrip.CustomerId);
        Assert.Equal(_transport.Id, savedTrip.TransportId);
        Assert.Equal(_hotel.Id, savedTrip.HotelId);

        Assert.Equal(TransportType.Bus, savedTrip.TransportType);
        Assert.Equal(TripStatus.Draft, savedTrip.Status);

        Assert.Equal(240m, savedTrip.TransportPrice);
        Assert.Equal(225m, savedTrip.HotelPrice);
        Assert.Equal(465m, savedTrip.TotalPrice);

        Assert.Single(savedTrip.SelectedServices);

        var selectedService = savedTrip.SelectedServices.Single();

        Assert.Equal(_hotelService.Id, selectedService.HotelServiceId);
        Assert.Equal(savedTrip.Id, selectedService.TripId);
        Assert.Equal(25m, selectedService.PriceAtBooking);

        _distanceServiceMock.Verify(
            service => service.GetDistanceKmAsync(
                It.IsAny<CalculateDistanceRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _tripRepositoryMock.Verify(
            repository => repository.AddAsync(
                It.IsAny<Trip>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("Plane", TransportType.Plane)]
    [InlineData("Train", TransportType.Train)]
    [InlineData("Ship", TransportType.Ship)]
    public async Task CreateAsync_SupportedTransport_CreatesTrip(
        string transportType,
        TransportType expectedType)
    {
        var request = CreateValidRequest();
        request.TransportType = transportType;
        _transport.Type = expectedType;

        var result = await _tripService.CreateAsync(request);

        Assert.True(result.Success);
        Assert.Null(result.ErrorCode);

        _tripRepositoryMock.Verify(
            repository => repository.AddAsync(
                It.Is<Trip>(trip => trip.TransportType == expectedType),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_InvalidTransportType_ReturnsError()
    {
        // Arrange
        var request = CreateValidRequest();
        request.TransportType = "Helicopter";

        // Act
        var result = await _tripService.CreateAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("INVALID_TRANSPORT_TYPE", result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_CustomerDoesNotExist_ReturnsError()
    {
        // Arrange
        _clientRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                _customer.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Customer?)null);

        // Act
        var result = await _tripService.CreateAsync(CreateValidRequest());

        // Assert
        Assert.False(result.Success);
        Assert.Equal("CLIENT_NOT_FOUND", result.ErrorCode);

        _tripRepositoryMock.Verify(
            repository => repository.AddAsync(
                It.IsAny<Trip>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_TransportDoesNotExist_ReturnsError()
    {
        // Arrange
        _transportRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                _transport.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Transport?)null);

        // Act
        var result = await _tripService.CreateAsync(CreateValidRequest());

        // Assert
        Assert.False(result.Success);
        Assert.Equal("TRANSPORT_NOT_FOUND", result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_RouteDoesNotMatch_ReturnsError()
    {
        // Arrange
        var request = CreateValidRequest();
        request.ToCity = "Vienna";

        // Act
        var result = await _tripService.CreateAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("TRANSPORT_ROUTE_MISMATCH", result.ErrorCode);

        _distanceServiceMock.Verify(
            service => service.GetDistanceKmAsync(
                It.IsAny<CalculateDistanceRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DepartureDateDoesNotMatch_ReturnsError()
    {
        // Arrange
        var request = CreateValidRequest();
        request.DepartureDate = _departureDate.AddDays(1);

        // Act
        var result = await _tripService.CreateAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("DEPARTURE_DATE_MISMATCH", result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_HotelDoesNotExist_ReturnsError()
    {
        // Arrange
        _hotelRepositoryMock
            .Setup(repository => repository.GetWithServicesAsync(
                _hotel.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hotel?)null);

        // Act
        var result = await _tripService.CreateAsync(CreateValidRequest());

        // Assert
        Assert.False(result.Success);
        Assert.Equal("HOTEL_NOT_FOUND", result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_ServiceDoesNotBelongToHotel_ReturnsError()
    {
        // Arrange
        var request = CreateValidRequest();
        request.SelectedServiceIds = new[] { Guid.NewGuid() };

        // Act
        var result = await _tripService.CreateAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("HOTEL_SERVICE_NOT_FOUND", result.ErrorCode);

        _tripRepositoryMock.Verify(
            repository => repository.AddAsync(
                It.IsAny<Trip>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DistanceCalculationFails_ReturnsError()
    {
        // Arrange
        _distanceServiceMock
            .Setup(service => service.GetDistanceKmAsync(
                It.IsAny<CalculateDistanceRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CalculateDistanceResult(
                false,
                null,
                "ROUTE_NOT_FOUND"));

        // Act
        var result = await _tripService.CreateAsync(CreateValidRequest());

        // Assert
        Assert.False(result.Success);
        Assert.Equal("ROUTE_NOT_FOUND", result.ErrorCode);

        _tripRepositoryMock.Verify(
            repository => repository.AddAsync(
                It.IsAny<Trip>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task BookingRequiresProfileAndHotelInArrivalCity()
    {
        var request = CreateValidRequest();
        var phone = _customer.Phone;
        _customer.Phone = " ";
        Assert.Equal("PROFILE_INCOMPLETE", (await _tripService.CreateAsync(request)).ErrorCode);

        _customer.Phone = phone;
        _hotel.City = "Berlin";
        var result = await _tripService.CreateAsync(request, _ => false);
        Assert.Equal("HOTEL_CITY_MISMATCH", result.ErrorCode);
        _tripRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Trip>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CustomerCannotSendPaymentWithoutProfile()
    {
        _customer.PassportNumber = "";
        var trip = new Trip { Id = Guid.NewGuid(), CustomerId = _customer.Id, Status = TripStatus.Confirmed };
        _tripRepositoryMock.Setup(r => r.GetByIdAsync(trip.Id, It.IsAny<CancellationToken>())).ReturnsAsync(trip);
        var result = await _tripService.ChangeStatusAsync(trip.Id, _customer.Id, TripStatus.PaymentPending);

        Assert.Equal("PROFILE_INCOMPLETE", result.ErrorCode);
        Assert.Equal(TripStatus.Confirmed, trip.Status);
    }

    [Theory]
    [InlineData(false, TripStatus.Confirmed, TripStatus.PaymentPending, null)]
    [InlineData(true, TripStatus.Confirmed, TripStatus.Paid, "INVALID_STATUS_TRANSITION")]
    [InlineData(false, TripStatus.PaymentPending, TripStatus.Paid, "ACCESS_DENIED")]
    [InlineData(false, TripStatus.PaymentPending, TripStatus.PaymentPending, "INVALID_STATUS_TRANSITION")]
    [InlineData(true, TripStatus.PaymentPending, TripStatus.Paid, null)]
    public async Task PaymentRequiresCustomerSubmissionAndAdministratorConfirmation(
        bool isAdmin, TripStatus before, TripStatus after, string? error)
    {
        _customer.IsAdmin = isAdmin;
        var trip = new Trip { Id = Guid.NewGuid(), CustomerId = _customer.Id, Status = before };
        _tripRepositoryMock.Setup(r => r.GetByIdAsync(trip.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(trip);
        _tripRepositoryMock.Setup(r => r.TryChangeStatusAsync(trip.Id, before, after, _customer.Id,
            null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _tripService.ChangeStatusAsync(trip.Id, _customer.Id, after);

        Assert.Equal(error, result.ErrorCode);
        Assert.Equal(error is null, result.Success);
        Assert.Equal(error is null ? after : before, trip.Status);
    }

    [Theory]
    [InlineData(false, TripStatus.Paid, "ACCESS_DENIED")]
    [InlineData(true, TripStatus.Confirmed, "INVALID_STATUS_TRANSITION")]
    [InlineData(true, TripStatus.PaymentPending, "INVALID_STATUS_TRANSITION")]
    [InlineData(true, TripStatus.Paid, null)]
    public async Task ReversePayment_RequiresAdministratorAndPaidTrip(
        bool isAdmin, TripStatus status, string? error)
    {
        _customer.IsAdmin = isAdmin;
        var trip = new Trip { Id = Guid.NewGuid(), CustomerId = _customer.Id, Status = status };
        _tripRepositoryMock.Setup(r => r.GetByIdAsync(trip.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(trip);
        _tripRepositoryMock.Setup(r => r.TryChangeStatusAsync(trip.Id, TripStatus.Paid,
            TripStatus.Confirmed, _customer.Id, It.Is<string?>(reason => !string.IsNullOrEmpty(reason)),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _tripService.ReversePaymentAsync(trip.Id, _customer.Id);

        Assert.Equal(error, result.ErrorCode);
        Assert.Equal(error is null, result.Success);
        Assert.Equal(error is null ? TripStatus.Confirmed : status, trip.Status);
        _tripRepositoryMock.Verify(r => r.TryChangeStatusAsync(trip.Id, TripStatus.Paid,
            TripStatus.Confirmed, _customer.Id, It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            error is null ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData(false, "Причина", "ACCESS_DENIED")]
    [InlineData(true, "   ", "REJECTION_REASON_REQUIRED")]
    [InlineData(true, "Причина", null)]
    public async Task RejectDraft_ValidatesRoleAndReason(bool isAdmin, string reason, string? error)
    {
        _customer.IsAdmin = isAdmin;
        var trip = new Trip { Id = Guid.NewGuid(), CustomerId = _customer.Id, Status = TripStatus.Draft };
        _tripRepositoryMock.Setup(r => r.GetByIdAsync(trip.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(trip);
        _tripRepositoryMock.Setup(r => r.TryChangeStatusAsync(trip.Id, TripStatus.Draft, TripStatus.Rejected,
            _customer.Id, reason, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _tripService.ChangeStatusAsync(trip.Id, _customer.Id, TripStatus.Rejected, reason: reason);

        Assert.Equal(error, result.ErrorCode);
        Assert.Equal(error is null, result.Success);
        Assert.Equal(error is null ? TripStatus.Rejected : TripStatus.Draft, trip.Status);
    }

    [Fact]
    public async Task CancelAsync_ExistingDraftTrip_CancelsTrip()
    {
        // Arrange
        var trip = new Trip
        {
            Id = Guid.NewGuid(),
            CustomerId = _customer.Id,
            Status = TripStatus.Draft
        };

        _tripRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                trip.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(trip);

        _tripRepositoryMock
            .Setup(repository => repository.TryChangeStatusAsync(trip.Id, TripStatus.Draft, TripStatus.Cancelled, It.IsAny<int>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _tripService.CancelAsync(trip.Id, _customer.Id);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(TripStatus.Cancelled, trip.Status);

        _tripRepositoryMock.Verify(
            repository => repository.TryChangeStatusAsync(trip.Id, TripStatus.Draft, TripStatus.Cancelled, It.IsAny<int>(), null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CancelAsync_PaidTrip_ReturnsError()
    {
        // Arrange
        var trip = new Trip
        {
            Id = Guid.NewGuid(),
            CustomerId = _customer.Id,
            Status = TripStatus.Paid
        };

        _tripRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                trip.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(trip);

        // Act
        var result = await _tripService.CancelAsync(trip.Id, _customer.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("TRIP_CANNOT_BE_CANCELLED", result.ErrorCode);

        _tripRepositoryMock.Verify(
            repository => repository.TryChangeStatusAsync(It.IsAny<Guid>(), It.IsAny<TripStatus>(), It.IsAny<TripStatus>(), It.IsAny<int>(), null,
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CancelAsync_TripDoesNotExist_ReturnsError()
    {
        // Arrange
        var tripId = Guid.NewGuid();

        _tripRepositoryMock
            .Setup(repository => repository.GetByIdAsync(
                tripId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Trip?)null);

        // Act
        var result = await _tripService.CancelAsync(tripId, _customer.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("TRIP_NOT_FOUND", result.ErrorCode);
    }

    [Fact]
    public async Task BookingsRequireAHotelInTheArrivalCity()
    {
        _hotel.City = "Владимир";
        var result = await _tripService.CreateAsync(CreateValidRequest());
        Assert.Equal("HOTEL_CITY_MISMATCH", result.ErrorCode);
        _tripRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Trip>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OvernightTripStartsAccommodationOnArrivalDate()
    {
        _transport.ArrivalDate = _transport.DepartureDate.AddDays(1);
        Trip? saved = null;
        _tripRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Trip>(), It.IsAny<CancellationToken>()))
            .Callback<Trip, CancellationToken>((trip, _) => saved = trip)
            .Returns(Task.CompletedTask);
        var result = await _tripService.CreateAsync(CreateValidRequest());
        Assert.True(result.Success);
        Assert.Equal(DateOnly.FromDateTime(_transport.ArrivalDate), saved?.CheckInDate);
    }

    [Fact]
    public async Task DepartureThatAlreadyPassedTodayIsUnavailable()
    {
        _transport.DepartureDate = DateTime.UtcNow.AddSeconds(-1);
        var request = CreateValidRequest();
        request.DepartureDate = _transport.DepartureDate;
        var result = await _tripService.CreateAsync(request);
        Assert.Equal(request.DepartureDate.Date == DateTime.UtcNow.Date ? "TRANSPORT_UNAVAILABLE" : "INVALID_DEPARTURE_DATE", result.ErrorCode);
        _tripRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Trip>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
