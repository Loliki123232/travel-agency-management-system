using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using Npgsql;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.IntegrationTests.Repositories;

public sealed class ApiBookingTests
{
    [Fact]
    public Task DesktopApi_BookingAndPaymentPersistAcrossRestarts() => PostgresTestDatabase.RunAsync(VerifyAsync);

    [Fact]
    public Task DesktopApi_SeedsAnAdminOnlyInAnEmptyDatabaseAndPreservesThePassword() =>
        PostgresTestDatabase.RunAsync(VerifyDemoAdminAsync);

    [Fact]
    public Task DesktopApi_DoesNotPromoteAnExistingAccountWithTheDemoEmail() =>
        PostgresTestDatabase.RunAsync(VerifyExistingAccountAsync);

    private const string DemoAdminEmail = "testadmin@gmail.com";
    private const string ChangedDemoPassword = "Changed-fixture-281";

    private static async Task VerifyDemoAdminAsync(string connection)
    {
        int adminId;
        await using (var server = await TestApi.StartAsync(connection, seedDemoAdmin: true))
        {
            await using var db = new NpgsqlConnection(connection);
            await db.OpenAsync();
            await using var admin = new NpgsqlCommand(
                """UPDATE "Customers" SET "PasswordHash" = $1 WHERE "Email" = $2 AND "IsAdmin" RETURNING "Id" """, db);
            admin.Parameters.AddWithValue(BCrypt.Net.BCrypt.HashPassword(ChangedDemoPassword));
            admin.Parameters.AddWithValue(DemoAdminEmail);
            adminId = Assert.IsType<int>(await admin.ExecuteScalarAsync());
        }

        await using var restarted = await TestApi.StartAsync(connection, seedDemoAdmin: true);
        using var session = restarted.NewClient();
        var login = await PostAsync<LoginResult>(session, "api/auth/login", new LoginRequest(DemoAdminEmail, ChangedDemoPassword));
        Assert.True(login.Success);
        var customer = Assert.IsType<ClientDto>(login.Client);
        Assert.True(customer.IsAdmin);
        Assert.Equal(adminId, customer.Id);
        Assert.Single((await session.GetFromJsonAsync<ClientDto[]>("api/admin/clients"))!);
    }

    private static async Task VerifyExistingAccountAsync(string connection)
    {
        await using (var server = await TestApi.StartAsync(connection))
        {
            using var customer = server.NewClient();
            var account = await RegisterAndLoginAsync(customer, DemoAdminEmail);
            Assert.False(account.IsAdmin);
        }

        await using var restarted = await TestApi.StartAsync(connection, seedDemoAdmin: true);
        using var session = restarted.NewClient();
        var login = await PostAsync<LoginResult>(session, "api/auth/login", new LoginRequest(DemoAdminEmail, Password));
        Assert.True(login.Success);
        Assert.False(Assert.IsType<ClientDto>(login.Client).IsAdmin);
        Assert.Equal(HttpStatusCode.Forbidden, (await session.GetAsync("api/admin/clients")).StatusCode);
    }

    private static async Task VerifyAsync(string connection)
    {
        Guid tripId;
        await using (var server = await TestApi.StartAsync(connection))
        {
            using var customer = server.NewClient();
            using var admin = server.NewClient();
            var own = await RegisterAndLoginAsync(customer, "client@example.test");
            var manager = await RegisterAndLoginAsync(admin, "admin@example.test");

            Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("api/admin/clients")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync($"api/clients/{manager.Id}")).StatusCode);
            var ownJson = await customer.GetStringAsync($"api/clients/{own.Id}");
            Assert.DoesNotContain("password", ownJson, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(HttpStatusCode.NoContent, (await customer.PutAsJsonAsync($"api/clients/{own.Id}",
                new ProfileRequest("Анна", "Морозова", null, "+79162345678", "1234567890"))).StatusCode);

            using (var grant = TestApi.StartProcess(connection, server.Url, args: ["grant-first-admin", "admin@example.test"]))
            {
                await grant.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(45));
                Assert.Equal(0, grant.ExitCode);
            }

            var catalog = Assert.IsType<Transport[]>(await customer.GetFromJsonAsync<Transport[]>("api/transports"));
            var hotels = Assert.IsType<Hotel[]>(await customer.GetFromJsonAsync<Hotel[]>("api/hotels"));
            Assert.All(catalog, t => Assert.Contains(hotels, h => h.City == t.ArrivalCity));
            var flight = catalog.First(t => t.ArrivalCity == "Сочи");
            var hotel = hotels.First(h => h.City == flight.ArrivalCity);
            var meal = hotel.Services.First(s => s.Category == HotelServiceCategory.Meal);
            var input = new CreateTripRequest
            {
                ClientId = manager.Id, FlightId = flight.Id, HotelId = hotel.Id, Nights = 2,
                FromCity = flight.DepartureCity, ToCity = flight.ArrivalCity, DepartureDate = flight.DepartureDate,
                TransportType = flight.Type.ToString(), SelectedServiceIds = [meal.Id]
            };
            var quote = (await PostAsync<TripQuoteResult>(customer, "api/trips/quote", input)).Price;
            Assert.NotNull(quote);
            Assert.Equal(meal.Price * 2, quote.Services);
            var modified = quote with { Services = quote.Services - 1 };
            Assert.Equal("PRICE_CHANGED", (await PostAsync<OperationResult>(customer, "api/trips",
                new BookingRequest(input, modified))).ErrorCode);
            Assert.Empty((await customer.GetFromJsonAsync<Trip[]>("api/trips"))!);
            Assert.True((await PostAsync<OperationResult>(customer, "api/trips", new BookingRequest(input, quote))).Success);
            var created = Assert.Single((await customer.GetFromJsonAsync<Trip[]>("api/trips"))!);
            tripId = created.Id;
            Assert.Equal(own.Id, created.CustomerId);
            Assert.Equal(DateOnly.FromDateTime(flight.ArrivalDate), created.CheckInDate);
            Assert.Equal(quote.Total, created.TotalPrice);
            Assert.False((await StatusAsync(customer, tripId, TripStatus.Confirmed)).Success);
            Assert.True((await StatusAsync(admin, tripId, TripStatus.Confirmed)).Success);
            Assert.True((await StatusAsync(customer, tripId, TripStatus.PaymentPending)).Success);
            Assert.True((await StatusAsync(admin, tripId, TripStatus.Paid)).Success);
            var history = Assert.Single((await admin.GetFromJsonAsync<Trip[]>("api/admin/trips"))!).History;
            Assert.Equal(new[] { TripStatus.Draft, TripStatus.Confirmed, TripStatus.PaymentPending, TripStatus.Paid },
                history.OrderBy(change => change.Id).Select(change => change.Status));
            var visible = Assert.Single((await customer.GetFromJsonAsync<Trip[]>("api/trips"))!);
            Assert.Empty(visible.History);
            Assert.Equal(TripStatus.Paid, visible.Status);
            Assert.NotNull(visible.PaidAtUtc);

            Assert.True((await PostAsync<OperationResult>(admin, $"api/trips/{tripId}/reverse-payment", new { })).Success);
            Assert.True((await StatusAsync(admin, tripId, TripStatus.Cancelled, "Изменение планов")).Success);
            Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync("api/admin/demo", null)).StatusCode);
            Assert.Equal(catalog.Length, (await customer.GetFromJsonAsync<Transport[]>("api/transports"))?.Length);
        }

        await using var restarted = await TestApi.StartAsync(connection);
        using var session = restarted.NewClient();
        var login = await PostAsync<LoginResult>(session, "api/auth/login", new LoginRequest("admin@example.test", Password));
        Assert.True(login.Success);
        var persisted = Assert.Single((await session.GetFromJsonAsync<Trip[]>("api/admin/trips"))!);
        Assert.Equal(tripId, persisted.Id);
        Assert.Equal(TripStatus.Cancelled, persisted.Status);
        Assert.Equal("Изменение планов", persisted.History.MaxBy(change => change.Id)?.Reason);
    }

    private const string Password = "Example-only-127";

    private static async Task<ClientDto> RegisterAndLoginAsync(HttpClient client, string email)
    {
        Assert.True((await PostAsync<RegisterResult>(client, "api/auth/register", new RegisterRequest(email, Password))).Success);
        var login = await PostAsync<LoginResult>(client, "api/auth/login", new LoginRequest(email, Password));
        Assert.True(login.Success);
        return Assert.IsType<ClientDto>(login.Client);
    }

    private static Task<OperationResult> StatusAsync(HttpClient client, Guid id, TripStatus status, string? reason = null) =>
        PostAsync<OperationResult>(client, $"api/trips/{id}/status", new TripStatusRequest((int)status, reason));

    private static async Task<T> PostAsync<T>(HttpClient client, string path, object payload)
    {
        using var response = await client.PostAsJsonAsync(path, payload);
        Assert.True(response.IsSuccessStatusCode, $"{path}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private sealed class TestApi(Process process, Uri url) : IAsyncDisposable
    {
        private Process ServerProcess { get; } = process;
        internal Uri Url => url;
        internal HttpClient NewClient() => new() { BaseAddress = url };

        internal static async Task<TestApi> StartAsync(string connection, bool seedDemoAdmin = false)
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            var address = new Uri($"http://127.0.0.1:{port}/");
            var server = new TestApi(StartProcess(connection, address, seedDemoAdmin: seedDemoAdmin), address);
            try
            {
                using var client = server.NewClient();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
                while (!timeout.IsCancellationRequested)
                {
                    if (server.ServerProcess.HasExited)
                        throw new InvalidOperationException($"API exited with {server.ServerProcess.ExitCode}.");
                    try
                    {
                        using var response = await client.GetAsync("health", timeout.Token);
                        if (response.IsSuccessStatusCode) return server;
                    }
                    catch (HttpRequestException) { }
                    await Task.Delay(250, timeout.Token);
                }
                throw new TimeoutException("API failed to start.");
            }
            catch
            {
                await server.DisposeAsync();
                throw;
            }
        }

        internal static Process StartProcess(string connection, Uri address, bool seedDemoAdmin = false, params string[] args)
        {
            var root = AppContext.BaseDirectory;
            var test = typeof(ApiBookingTests).Assembly.GetName().Name;
            var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
            foreach (var argument in new[] { "exec", "--runtimeconfig", Path.Combine(root, $"{test}.runtimeconfig.json"),
                "--depsfile", Path.Combine(root, $"{test}.deps.json"), Path.Combine(root, "TravelAgencyManagementSystem.Api.dll") }.Concat(args))
                info.ArgumentList.Add(argument);
            info.Environment["ConnectionStrings__DefaultConnection"] = connection;
            info.Environment["ASPNETCORE_URLS"] = address.ToString();
            info.Environment["SeedDemoData"] = "true";
            info.Environment["SeedDemoAdmin"] = seedDemoAdmin ? "true" : "false";
            return Process.Start(info) ?? throw new InvalidOperationException("Failed to start API.");
        }

        public async ValueTask DisposeAsync()
        {
            if (!ServerProcess.HasExited)
                ServerProcess.Kill(entireProcessTree: true);
            await ServerProcess.WaitForExitAsync();
            ServerProcess.Dispose();
        }
    }
}
