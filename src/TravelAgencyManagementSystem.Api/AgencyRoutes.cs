using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Data.Seed;
using TravelAgencyManagementSystem.Domain;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;
using TravelAgencyManagementSystem.Services.Services;

namespace TravelAgencyManagementSystem.Api;

internal static class AgencyRoutes
{
    internal static void MapAgencyRoutes(this WebApplication app, Func<Customer, ClaimsPrincipal> principalFor)
    {
        var api = app.MapGroup("/api");
        var auth = api.MapGroup("/auth");
        auth.MapPost("/register", (RegisterRequest input, IAuthService service, CancellationToken ct) =>
                service.RegisterAsync(input, ct))
            .RequireRateLimiting("public-auth");
        auth.MapPost("/login", async (LoginRequest input, IAuthService service, IClientRepository clients,
                HttpContext context, CancellationToken ct) =>
            {
                var result = await service.LoginAsync(input, ct);
                if (result.Client is { } client && await clients.GetByIdAsync(client.Id, ct) is { } customer)
                    await context.SignInAsync(principalFor(customer));
                else if (result.Success)
                    return new LoginResult(false, null, "INVALID_CREDENTIALS");
                return result;
            })
            .RequireRateLimiting("public-auth");
        auth.MapDelete("/session", async (HttpContext context) => await context.SignOutAsync());
        auth.MapPost("/password/code", (EmailRequest input, PasswordResetService service, CancellationToken ct) =>
                service.RequestAsync(input.Email, ct))
            .RequireRateLimiting("public-auth");
        auth.MapPost("/password/reset", (PasswordResetRequest input, PasswordResetService service, CancellationToken ct) =>
                service.ResetAsync(input.Email, input.Code ?? "", input.Password, input.Confirmation, ct))
            .RequireRateLimiting("public-auth");
        auth.MapPut("/password", async (PasswordChangeRequest input, ClaimsPrincipal user, IAuthService service,
                IClientRepository clients, HttpContext context, CancellationToken ct) =>
            {
                var result = await service.ChangePasswordAsync(user.Id(), input.CurrentPassword, input.Password,
                    input.Confirmation, ct);
                if (result.Success && await clients.GetByIdAsync(user.Id(), ct) is { } customer)
                    await context.SignInAsync(principalFor(customer));
                return result;
            })
            .RequireAuthorization().RequireRateLimiting("public-auth");

        api.MapGet("/hotels", (IHotelRepository hotels, CancellationToken ct) => hotels.GetAllAsync(ct));
        api.MapGet("/hotels/{id:guid}", async (Guid id, IHotelRepository hotels, CancellationToken ct) =>
            await hotels.GetWithServicesAsync(id, ct) is { } hotel ? Results.Ok(hotel) : Results.NotFound())
            .Produces<Hotel>();
        api.MapGet("/transports", async (ITransportRepository transports, CancellationToken ct) =>
            (await transports.FindAsync(cancellationToken: ct)).Where(t => t.DepartureDate > DateTime.UtcNow).ToArray());

        var account = api.MapGroup("/clients").RequireAuthorization();
        account.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, IClientRepository clients, CancellationToken ct) =>
        {
            if (id != user.Id() && !user.IsInRole("admin")) return Results.Forbid();
            var customer = await clients.GetByIdAsync(id, ct);
            return customer is null ? Results.NotFound() : Results.Ok(ToDto(customer));
        }).Produces<ClientDto>();
        account.MapPut("/{id:int}", async (int id, ProfileRequest input, ClaimsPrincipal user,
            IClientRepository clients, CancellationToken ct) =>
        {
            if (id != user.Id() && !user.IsInRole("admin")) return Results.Forbid();
            var editingOwnProfile = id == user.Id();
            if (!InputValidation.IsPersonName(input.FirstName) || !InputValidation.IsPersonName(input.LastName) ||
                !InputValidation.IsPhone(input.Phone) ||
                (editingOwnProfile && (!InputValidation.IsPassportNumber(input.PassportNumber) ||
                 (!string.IsNullOrWhiteSpace(input.MiddleName) && !InputValidation.IsPersonName(input.MiddleName)))))
                return Results.BadRequest();
            var customer = await clients.GetByIdAsync(id, ct);
            if (customer is null) return Results.NotFound();
            customer.FirstName = input.FirstName.Trim();
            customer.LastName = input.LastName.Trim();
            customer.Phone = input.Phone.Trim();
            if (editingOwnProfile)
            {
                customer.MiddleName = input.MiddleName?.Trim() ?? "";
                customer.PassportNumber = input.PassportNumber.Trim();
            }
            await clients.UpdateAsync(customer, ct);
            return Results.NoContent();
        });

        var payments = api.MapGroup("/payments").RequireAuthorization();
        payments.MapGet("/", (ClaimsPrincipal user, IPaymentMethodRepository store, CancellationToken ct) =>
            store.GetByCustomerIdAsync(user.Id(), ct));
        payments.MapPost("/", async (PaymentInput input, ClaimsPrincipal user, IPaymentMethodRepository store, CancellationToken ct) =>
        {
            if (!InputValidation.IsPersonName(input.CardHolder, 150) || !InputValidation.IsCardSuffix(input.LastFourDigits) ||
                !InputValidation.IsCardExpiry(input.ExpiryDate, DateTime.UtcNow))
                return Results.BadRequest();
            await store.AddAsync(new PaymentMethod
            {
                CustomerId = user.Id(), CardHolder = input.CardHolder.Trim(),
                MaskedCardNumber = "**** **** **** " + input.LastFourDigits.Trim(), ExpiryDate = input.ExpiryDate.Trim()
            }, ct);
            return Results.NoContent();
        });
        payments.MapDelete("/{id:int}", async (int id, ClaimsPrincipal user, IPaymentMethodRepository store, CancellationToken ct) =>
        {
            var method = await store.GetByIdAsync(id, ct);
            if (method?.CustomerId != user.Id()) return Results.NotFound();
            await store.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        var trips = api.MapGroup("/trips").RequireAuthorization();
        trips.MapGet("/", async (ClaimsPrincipal user, ITripRepository store, CancellationToken ct) =>
            (await store.GetByCustomerIdAsync(user.Id(), ct)).Select(t => TripForClient(t, false)).ToArray());
        trips.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, ITripRepository store, CancellationToken ct) =>
        {
            var trip = await store.GetByIdAsync(id, ct);
            var admin = user.IsInRole("admin");
            return trip is null || (trip.CustomerId != user.Id() && !admin)
                ? Results.NotFound() : Results.Ok(TripForClient(trip, admin));
        }).Produces<Trip>();
        trips.MapPost("/quote", (CreateTripRequest request, ClaimsPrincipal user, ITripService service, CancellationToken ct) =>
        {
            request.ClientId = user.Id();
            return service.QuoteAsync(request, ct);
        });
        trips.MapPost("/", async (BookingRequest input, ClaimsPrincipal user, ITripService service, CancellationToken ct) =>
        {
            if (input.Trip is null || input.ConfirmedPrice is null)
                return new OperationResult(false, "BOOKING_NOT_CONFIRMED");
            input.Trip.ClientId = user.Id();
            var result = await service.CreateAsync(input.Trip, price => price == input.ConfirmedPrice, ct);
            return result.ErrorCode == "BOOKING_NOT_CONFIRMED" ? new OperationResult(false, "PRICE_CHANGED") : result;
        });
        trips.MapPost("/{id:guid}/status", (Guid id, TripStatusRequest input, ClaimsPrincipal user,
            ITripService service, CancellationToken ct) =>
        {
            var status = (TripStatus)input.Status;
            return Enum.IsDefined(status) ? service.ChangeStatusAsync(id, user.Id(), status, ct, input.Reason)
                : Task.FromResult(new OperationResult(false, "INVALID_STATUS_TRANSITION"));
        });
        trips.MapPost("/{id:guid}/reverse-payment", (Guid id, ClaimsPrincipal user, ITripService service, CancellationToken ct) =>
                service.ReversePaymentAsync(id, user.Id(), ct))
            .RequireAuthorization("admin");

        var admin = api.MapGroup("/admin").RequireAuthorization("admin");
        admin.MapGet("/clients", async (IClientRepository clients, CancellationToken ct) =>
            (await clients.GetAllAsync(ct)).Select(ToDto).ToArray());
        admin.MapPut("/clients/{id:int}/role", (int id, RoleRequest request, ClaimsPrincipal user,
            IClientRepository clients, CancellationToken ct) => clients.TrySetAdminRoleAsync(user.Id(), id, request.IsAdmin, ct));
        admin.MapDelete("/clients/{id:int}", async (int id, ClaimsPrincipal user, IClientRepository clients, CancellationToken ct) =>
        {
            if (id == user.Id()) return Results.BadRequest();
            await clients.DeleteAsync(id, ct);
            return Results.NoContent();
        });
        admin.MapGet("/trips", async (ITripRepository store, CancellationToken ct) =>
            (await store.GetAllAsync(ct)).Select(t => TripForClient(t, true)).ToArray());
        admin.MapGet("/transports", (ITransportRepository store, CancellationToken ct) =>
            store.FindAsync(cancellationToken: ct));
        admin.MapPost("/transports", (Transport item, ITransportRepository store, CancellationToken ct) => SaveTransport(null, item, store, ct));
        admin.MapPut("/transports/{id:guid}", (Guid id, Transport item, ITransportRepository store, CancellationToken ct) => SaveTransport(id, item, store, ct));
        admin.MapDelete("/transports/{id:guid}", async (Guid id, ITransportRepository store, CancellationToken ct) => await store.DeleteAsync(id, ct));
        admin.MapPost("/hotels", (Hotel item, IHotelRepository store, CancellationToken ct) => SaveHotel(null, item, store, ct));
        admin.MapPut("/hotels/{id:guid}", (Guid id, Hotel item, IHotelRepository store, CancellationToken ct) => SaveHotel(id, item, store, ct));
        admin.MapDelete("/hotels/{id:guid}", async (Guid id, IHotelRepository store, CancellationToken ct) => await store.DeleteAsync(id, ct));
        admin.MapPost("/hotels/{hotelId:guid}/services", (Guid hotelId, HotelService item, IHotelRepository store, CancellationToken ct) =>
            SaveService(hotelId, null, item, store, ct));
        admin.MapPut("/hotels/{hotelId:guid}/services/{id:guid}", (Guid hotelId, Guid id, HotelService item,
            IHotelRepository store, CancellationToken ct) => SaveService(hotelId, id, item, store, ct));
        admin.MapDelete("/hotels/{hotelId:guid}/services/{id:guid}", async (Guid hotelId, Guid id, IHotelRepository store,
            CancellationToken ct) => await store.DeleteServiceAsync(hotelId, id, ct));
        admin.MapPost("/demo", (TourDbContext db, CancellationToken ct) => DemoDataSeeder.RefreshAsync(db, ct));
    }

    private static int Id(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    private static ClientDto ToDto(Customer c) =>
        new(c.Id, c.Email, c.FirstName, c.LastName, c.MiddleName, c.Phone, c.PassportNumber, c.IsAdmin);

    private static Trip TripForClient(Trip trip, bool includeHistory)
    {
        if (trip.Status == TripStatus.Paid)
            trip.PaidAtUtc = trip.History.Where(change => change.Status == TripStatus.Paid)
                .MaxBy(change => change.Id)?.ChangedAtUtc;
        if (!includeHistory)
            trip.History.Clear();
        foreach (var selection in trip.SelectedServices)
            selection.Trip = null!;
        return trip;
    }

    private static bool ValidMoney(decimal value, bool allowZero = false) =>
        InputValidation.TryMoney(value.ToString(CultureInfo.InvariantCulture), allowZero, out _);

    private static async Task<IResult> SaveTransport(Guid? id, Transport item, ITransportRepository store, CancellationToken ct)
    {
        if (!Enum.IsDefined(item.Type) || !InputValidation.IsCity(item.DepartureCity) || !InputValidation.IsCity(item.ArrivalCity) ||
            string.Equals(item.DepartureCity.Trim(), item.ArrivalCity.Trim(), StringComparison.OrdinalIgnoreCase) ||
            item.DepartureDate.Kind != DateTimeKind.Utc || item.ArrivalDate.Kind != DateTimeKind.Utc ||
            item.DepartureDate <= DateTime.UtcNow || item.ArrivalDate <= item.DepartureDate || !ValidMoney(item.PricePerKilometer) ||
            (item.RouteDistanceKm is double km && (!double.IsFinite(km) || km is <= 0 or > 100_000)))
            return Results.BadRequest();

        item.Id = id ?? Guid.NewGuid();
        item.DepartureCity = item.DepartureCity.Trim();
        item.ArrivalCity = item.ArrivalCity.Trim();
        if (id is null)
            await store.AddAsync(item, ct);
        else
            await store.UpdateAsync(item, ct);
        return Results.NoContent();
    }

    private static async Task<IResult> SaveHotel(Guid? id, Hotel item, IHotelRepository store, CancellationToken ct)
    {
        if (!InputValidation.IsCatalogLabel(item.Name, 200) || !InputValidation.IsCity(item.City) ||
            item.Address?.Length > 250 || item.Description?.Length > 2000 ||
            !Enum.IsDefined(item.Category) || !ValidMoney(item.BasePricePerNight))
            return Results.BadRequest();

        item.Id = id ?? Guid.NewGuid();
        item.Name = item.Name.Trim();
        item.City = item.City!.Trim();
        item.Services = [];
        if (id is null)
            await store.AddAsync(item, ct);
        else
            await store.UpdateAsync(item, ct);
        return Results.NoContent();
    }

    private static async Task<IResult> SaveService(Guid hotelId, Guid? id, HotelService item, IHotelRepository store, CancellationToken ct)
    {
        if (!InputValidation.IsCatalogLabel(item.Name, 150) || !Enum.IsDefined(item.Category) || !ValidMoney(item.Price, true))
            return Results.BadRequest();

        item.Id = id ?? Guid.NewGuid();
        item.HotelId = hotelId;
        item.Name = item.Name.Trim();
        await store.SaveServiceAsync(item, id is null, ct);
        return Results.NoContent();
    }
}
