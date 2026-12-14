using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf;

public sealed class AgencyApiClient : IDisposable
{
    private readonly CookieContainer _cookies = new();
    private readonly HttpClient _http;

    public AgencyApiClient(Uri baseAddress)
    {
        _http = new HttpClient(new HttpClientHandler { CookieContainer = _cookies, AllowAutoRedirect = false })
        {
            BaseAddress = baseAddress,
            Timeout = TimeSpan.FromSeconds(60)
        };
    }

    public Task CheckHealthAsync(CancellationToken ct) => SendAsync(HttpMethod.Get, "health", null, ct);

    public Task<LoginResult> LoginAsync(LoginRequest input) => PostAsync<LoginResult>("auth/login", input);
    public Task<RegisterResult> RegisterAsync(RegisterRequest input) => PostAsync<RegisterResult>("auth/register", input);

    public async Task LogoutAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try { await SendAsync(HttpMethod.Delete, "api/auth/session", null, timeout.Token); }
        catch (HttpRequestException) { }
        catch (OperationCanceledException) { }
        finally
        {
            foreach (Cookie cookie in _cookies.GetCookies(new Uri(_http.BaseAddress!, "api/auth/session")))
                cookie.Expired = true;
        }
    }

    public async Task<OperationResult> ChangePasswordAsync(string current, string password, string confirmation)
    {
        using var response = await _http.PutAsJsonAsync("api/auth/password", new PasswordChangeRequest(current, password, confirmation));
        return await ReadAsync<OperationResult>(response, default);
    }

    public Task<OperationResult> RequestResetAsync(string email, CancellationToken ct) =>
        PostAsync<OperationResult>("auth/password/code", new EmailRequest(email), ct);

    public Task<OperationResult> ResetPasswordAsync(string email, string code, string password, string confirmation, CancellationToken ct) =>
        PostAsync<OperationResult>("auth/password/reset", new PasswordResetRequest(email, code, password, confirmation), ct);

    public Task<Hotel[]> GetHotelsAsync() => GetAsync<Hotel[]>("hotels");
    public Task<Hotel?> GetHotelAsync(Guid id) => GetOptionalAsync<Hotel>($"hotels/{id}");
    public Task<Transport[]> GetTransportsAsync(bool adminCatalog = false) =>
        GetAsync<Transport[]>(adminCatalog ? "admin/transports" : "transports");

    public async Task<Customer[]> GetClientsAsync() =>
        (await GetAsync<ClientDto[]>("admin/clients")).Select(ToCustomer).ToArray();

    public async Task<Customer?> GetClientAsync(int id) =>
        await GetOptionalAsync<ClientDto>($"clients/{id}") is { } dto ? ToCustomer(dto) : null;

    public Task UpdateClientAsync(Customer client) =>
        SendAsync(HttpMethod.Put, $"api/clients/{client.Id}", new ProfileRequest(client.FirstName, client.LastName,
            client.MiddleName, client.Phone, client.PassportNumber));

    public async Task<bool> SetAdminRoleAsync(int id, bool isAdmin)
    {
        using var response = await _http.PutAsJsonAsync($"api/admin/clients/{id}/role", new RoleRequest(isAdmin));
        return await ReadAsync<bool>(response, default);
    }

    public Task DeleteClientAsync(int id) => SendAsync(HttpMethod.Delete, $"api/admin/clients/{id}");
    public Task<PaymentMethod[]> GetPaymentsAsync() => GetAsync<PaymentMethod[]>("payments");

    public Task AddPaymentAsync(PaymentMethod method) =>
        SendAsync(HttpMethod.Post, "api/payments", new PaymentInput(method.CardHolder, method.MaskedCardNumber[^4..], method.ExpiryDate));

    public Task DeletePaymentAsync(int id) => SendAsync(HttpMethod.Delete, $"api/payments/{id}");
    public Task<Trip[]> GetTripsAsync(bool all = false) => GetAsync<Trip[]>(all ? "admin/trips" : "trips");
    public Task<Trip?> GetTripAsync(Guid id) => GetOptionalAsync<Trip>($"trips/{id}");

    public async Task<OperationResult> CreateTripAsync(CreateTripRequest request, Func<TripPriceQuote, bool> confirm)
    {
        var quote = await PostAsync<TripQuoteResult>("trips/quote", request);
        if (quote.Price is null) return new(false, quote.ErrorCode);
        if (!confirm(quote.Price)) return new(false, "BOOKING_NOT_CONFIRMED");
        return await PostAsync<OperationResult>("trips", new BookingRequest(request, quote.Price));
    }

    public Task<OperationResult> SetTripStatusAsync(Guid id, TripStatus status, string? reason = null) =>
        PostAsync<OperationResult>($"trips/{id}/status", new TripStatusRequest((int)status, reason));

    public Task<OperationResult> ReversePaymentAsync(Guid id) =>
        PostAsync<OperationResult>($"trips/{id}/reverse-payment", new { });

    public Task RefreshDemoAsync() => SendAsync(HttpMethod.Post, "api/admin/demo");

    public Task AddHotelAsync(Hotel item) => SendAsync(HttpMethod.Post, "api/admin/hotels", item);
    public Task UpdateHotelAsync(Hotel item) => SendAsync(HttpMethod.Put, $"api/admin/hotels/{item.Id}", item);
    public Task DeleteHotelAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/admin/hotels/{id}");
    public Task AddTransportAsync(Transport item) => SendAsync(HttpMethod.Post, "api/admin/transports", item);
    public Task UpdateTransportAsync(Transport item) => SendAsync(HttpMethod.Put, $"api/admin/transports/{item.Id}", item);
    public Task DeleteTransportAsync(Guid id) => SendAsync(HttpMethod.Delete, $"api/admin/transports/{id}");

    public Task SaveHotelServiceAsync(HotelService item, bool isNew) =>
        isNew ? SendAsync(HttpMethod.Post, $"api/admin/hotels/{item.HotelId}/services", item) :
            SendAsync(HttpMethod.Put, $"api/admin/hotels/{item.HotelId}/services/{item.Id}", item);

    public Task DeleteHotelServiceAsync(Guid hotelId, Guid id) =>
        SendAsync(HttpMethod.Delete, $"api/admin/hotels/{hotelId}/services/{id}");

    private async Task<T> GetAsync<T>(string path)
    {
        using var response = await _http.GetAsync("api/" + path);
        return await ReadAsync<T>(response, default);
    }

    private async Task<T?> GetOptionalAsync<T>(string path) where T : class
    {
        using var response = await _http.GetAsync("api/" + path);
        return response.StatusCode == HttpStatusCode.NotFound ? null : await ReadAsync<T>(response, default);
    }

    private async Task<T> PostAsync<T>(string path, object payload, CancellationToken ct = default)
    {
        using var response = await _http.PostAsJsonAsync("api/" + path, payload, ct);
        return await ReadAsync<T>(response, ct);
    }

    private async Task SendAsync(HttpMethod method, string path, object? payload = null, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, path);
        if (payload is not null) request.Content = JsonContent.Create(payload);
        using var response = await _http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct)
            ?? throw new HttpRequestException("API response did not contain the expected data.");
    }

    private static Customer ToCustomer(ClientDto dto) => new()
    {
        Id = dto.Id, Email = dto.Email, FirstName = dto.FirstName, LastName = dto.LastName, MiddleName = dto.MiddleName,
        Phone = dto.Phone, PassportNumber = dto.PassportNumber, IsAdmin = dto.IsAdmin
    };

    public void Dispose() => _http.Dispose();
}
