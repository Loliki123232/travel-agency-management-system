
using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private long _adminTripsVersion;
    private long _clientTripsVersion;
    private readonly IAuthService _authService;
    private readonly IHotelRepository _hotelRepository;
    private readonly ITransportRepository _transportRepository;
    private readonly ITripService _tripService;
    private readonly ITripRepository _tripRepository;
    private readonly IClientRepository _clientRepository;
    private readonly IPaymentMethodRepository _paymentMethodRepository;

    public MainViewModel(
        IServiceScopeFactory scopeFactory,
        IAuthService authService,
        IHotelRepository hotelRepository,
        ITransportRepository transportRepository,
        ITripService tripService,
        ITripRepository tripRepository,
        IClientRepository clientRepository,
        IPaymentMethodRepository paymentMethodRepository)
    {
        _scopeFactory = scopeFactory;
        _authService = authService;
        _hotelRepository = hotelRepository;
        _transportRepository = transportRepository;
        _tripService = tripService;
        _tripRepository = tripRepository;
        _clientRepository = clientRepository;
        _paymentMethodRepository = paymentMethodRepository;
    }

    [ObservableProperty]
    private string _title = "Travel Agency Management System";

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _passwordConfirmation = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    [NotifyPropertyChangedFor(nameof(FormDescription))]
    [NotifyPropertyChangedFor(nameof(SubmitButtonText))]
    [NotifyPropertyChangedFor(nameof(SwitchPrompt))]
    [NotifyPropertyChangedFor(nameof(SwitchButtonText))]
    private bool _isLoginMode = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WelcomeMessage))]
    private ClientDto? _currentClient;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentSectionTitle))]
    [NotifyPropertyChangedFor(nameof(CurrentSectionDescription))]
    private string _currentSection = "Home";

    // Каталог отелей

    [ObservableProperty]
    private bool _isHotelsLoading;

    [ObservableProperty]
    private string _hotelCatalogMessage = "Выберите раздел «Отели».";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedHotel))]
    private HotelCardViewModel? _selectedHotel;

    public ObservableCollection<HotelCardViewModel> Hotels { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleHotels))]
    private int _hotelStarFilter;

    public IEnumerable<HotelCardViewModel> VisibleHotels => HotelStarFilter switch
    {
        1 => Hotels.Where(hotel => hotel.Stars == 3),
        2 => Hotels.Where(hotel => hotel.Stars == 4),
        3 => Hotels.Where(hotel => hotel.Stars == 5),
        _ => Hotels
    };

    public bool HasSelectedHotel => SelectedHotel is not null;

    // Каталог транспорта

    [ObservableProperty]
    private bool _isTransportsLoading;

    [ObservableProperty]
    private string _transportCatalogMessage = "Выберите раздел «Транспорт».";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedTransport))]
    private TransportCardViewModel? _selectedTransport;

    public ObservableCollection<TransportCardViewModel> Transports { get; } = [];

    public bool HasSelectedTransport => SelectedTransport is not null;

    [ObservableProperty]
    private int _nights = 3;

    [ObservableProperty]
    private DateTime? _returnDate = DateTime.Today.AddDays(3);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTripMessage))]
    private string _tripMessage = string.Empty;

    [ObservableProperty]
    private bool _isTripError;

    [ObservableProperty]
    private bool _isTripsLoading;

    [ObservableProperty]
    private bool _hasTrips;

    [ObservableProperty]
    private string _profileFirstName = string.Empty;

    [ObservableProperty]
    private string _profileLastName = string.Empty;

    [ObservableProperty]
    private string _profileMiddleName = string.Empty;

    [ObservableProperty]
    private string _profilePhone = string.Empty;

    [ObservableProperty]
    private string _profilePassportNumber = string.Empty;

    [ObservableProperty]
    private string _profileMessage = string.Empty;

    [ObservableProperty]
    private string _adminMessage = string.Empty;

    [ObservableProperty]
    private string _adminHotelName = string.Empty;

    [ObservableProperty]
    private string _adminHotelStars = "3";

    [ObservableProperty]
    private string _adminHotelPrice = "100";

    [ObservableProperty]
    private Hotel? _selectedAdminHotel;

    [ObservableProperty]
    private Customer? _selectedAdminClient;

    [ObservableProperty]
    private string _adminClientFirstName = string.Empty;

    [ObservableProperty]
    private string _adminClientLastName = string.Empty;

    [ObservableProperty]
    private string _adminClientPhone = string.Empty;

    [ObservableProperty]
    private string _paymentCardHolder = string.Empty;

    [ObservableProperty]
    private string _paymentMaskedNumber = string.Empty;

    [ObservableProperty]
    private string _paymentExpiry = string.Empty;

    [ObservableProperty]
    private string _paymentMessage = string.Empty;

    public ObservableCollection<PaymentMethod> PaymentMethods { get; } = [];

    public ObservableCollection<Customer> AdminClients { get; } = [];
    public ObservableCollection<Trip> AdminTrips { get; } = [];
    public ObservableCollection<Hotel> AdminHotels { get; } = [];

    public bool HasTripMessage => !string.IsNullOrWhiteSpace(TripMessage);

    public ObservableCollection<TripCardViewModel> Trips { get; } = [];

    // Свойства авторизации

    public string FormTitle =>
        IsLoginMode ? "С возвращением!" : "Создать аккаунт";

    public string FormDescription =>
        IsLoginMode
            ? "Войдите, чтобы продолжить планирование путешествия."
            : "Зарегистрируйтесь, чтобы пользоваться возможностями системы.";

    public string SubmitButtonText =>
        IsLoginMode ? "Войти в аккаунт" : "Зарегистрироваться";

    public string SwitchPrompt =>
        IsLoginMode ? "Ещё нет аккаунта?" : "Уже есть аккаунт?";

    public string SwitchButtonText =>
        IsLoginMode ? "Регистрация" : "Войти";

    public bool HasStatusMessage =>
        !string.IsNullOrWhiteSpace(StatusMessage);

    public string WelcomeMessage =>
        CurrentClient is null
            ? "Добро пожаловать!"
            : $"Здравствуйте, {CurrentClient.FirstName}!";

    public string CurrentSectionTitle => CurrentSection switch
    {
        "Home" => "Главная",
        "Hotels" => "Отели",
        "Transport" => "Транспорт",
        "Trips" => "Мои поездки",
        "Profile" => "Профиль клиента",
        "Admin" => "Панель администратора",
        _ => "Главная"
    };

    public string CurrentSectionDescription => CurrentSection switch
    {
        "Home" => "Обзор вашего туристического кабинета.",
        "Hotels" => "Выбирайте отели и дополнительные услуги.",
        "Transport" => "Выбирайте транспорт и подходящие рейсы.",
        "Trips" => "Оформление бронирования и история ваших поездок.",
        "Profile" => "Контактные и паспортные данные вашего аккаунта.",
        "Admin" => "Управление клиентами, поездками и каталогом отелей.",
        _ => "Обзор вашего туристического кабинета."
    };

    private bool CanSubmit() => !IsBusy;

    partial void OnIsLoginModeChanged(bool value)
    {
        Password = string.Empty;
        StatusMessage = string.Empty;
        IsError = false;
    }

    partial void OnSelectedHotelChanged(HotelCardViewModel? value)
    {
        foreach (var hotel in Hotels)
        {
            hotel.IsSelected = hotel == value;
        }
    }

    partial void OnSelectedTransportChanged(TransportCardViewModel? value)
    {
        foreach (var transport in Transports)
        {
            transport.IsSelected = transport == value;
        }

        if (value is not null)
            ReturnDate = value.DepartureDate.Date.AddDays(Math.Max(1, Nights));
    }

    partial void OnNightsChanged(int value)
    {
        if (SelectedTransport is not null && value > 0)
            ReturnDate = SelectedTransport.DepartureDate.Date.AddDays(value);
    }

    partial void OnReturnDateChanged(DateTime? value)
    {
        if (SelectedTransport is null || value is null)
            return;

        var departure = SelectedTransport.DepartureDate.Date;
        if (value.Value.Date <= departure)
        {
            ReturnDate = departure.AddDays(1);
            return;
        }

        Nights = (value.Value.Date - departure).Days;
    }

    // Переключение режима авторизации

    [RelayCommand]
    private void SwitchMode()
    {
        IsLoginMode = !IsLoginMode;
    }

    // Выбор отеля

    [RelayCommand]
    private void SelectHotel(HotelCardViewModel? hotel)
    {
        if (hotel is not null)
        {
            SelectedHotel = hotel;
        }
    }

    // Выбор транспорта

    [RelayCommand]
    private void SelectTransport(TransportCardViewModel? transport)
    {
        if (transport is not null)
        {
            SelectedTransport = transport;
        }
    }

    // Навигация по разделам

    [RelayCommand]
    private async Task NavigateAsync(string section)
    {
        if (section is not ("Home" or "Hotels" or "Transport" or "Trips" or "Profile" or "Admin"))
        {
            return;
        }

        if (CurrentClient is null || (section == "Admin" && !CurrentClient.IsAdmin))
        {
            return;
        }

        CurrentSection = section;

        if (section == "Hotels")
        {
            await LoadHotelsAsync();
        }

        if (section == "Transport")
        {
            await LoadTransportsAsync();
        }

        if (section == "Trips")
        {
            await LoadTripsAsync();
        }

        if (section == "Admin")
        {
            await LoadAdminAsync();
        }

        if (section == "Profile")
        {
            await LoadPaymentMethodsAsync();
        }
    }

    // Загрузка отелей

    private async Task LoadHotelsAsync()
    {
        if (IsHotelsLoading || Hotels.Count > 0)
        {
            return;
        }

        IsHotelsLoading = true;
        HotelCatalogMessage = "Загружаем каталог отелей...";

        try
        {
            var hotels = await _hotelRepository.GetAllAsync();

            Hotels.Clear();

            foreach (var hotel in hotels)
            {
                Hotels.Add(new HotelCardViewModel(hotel));
            }
            OnPropertyChanged(nameof(VisibleHotels));

            HotelCatalogMessage = Hotels.Count == 0
                ? "В каталоге пока нет отелей."
                : $"Найдено отелей: {Hotels.Count}";
        }
        catch (Exception)
        {
            HotelCatalogMessage =
                "Не удалось загрузить отели. Проверьте подключение к базе данных.";
        }
        finally
        {
            IsHotelsLoading = false;
        }
    }

    // Загрузка транспорта

    private async Task LoadTransportsAsync()
    {
        if (IsTransportsLoading || Transports.Count > 0)
        {
            return;
        }

        IsTransportsLoading = true;
        TransportCatalogMessage = "Загружаем доступный транспорт...";

        try
        {
            var transports = await _transportRepository.FindAsync();

            Transports.Clear();

            foreach (var transport in transports)
            {
                Transports.Add(new TransportCardViewModel(transport));
            }

            TransportCatalogMessage = Transports.Count == 0
                ? "Доступных рейсов пока нет."
                : $"Найдено рейсов: {Transports.Count}";
        }
        catch (Exception)
        {
            TransportCatalogMessage =
                "Не удалось загрузить транспорт. Проверьте подключение к базе данных.";
        }
        finally
        {
            IsTransportsLoading = false;
        }
    }


    public async Task RefreshVisibleOrdersAsync()
    {
        var client = CurrentClient;
        var section = CurrentSection;
        var adminTripsVersion = _adminTripsVersion;
        var clientTripsVersion = _clientTripsVersion;
        if (client is null || section is not ("Trips" or "Admin")) return;

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITripRepository>();
        if (section == "Admin")
        {
            if (!client.IsAdmin) return;
            var customers = scope.ServiceProvider.GetRequiredService<IClientRepository>();
            if ((await customers.GetByIdAsync(client.Id))?.IsAdmin != true) return;
        }
        var rows = section == "Admin" ? await repository.GetAllAsync() : await repository.GetByCustomerIdAsync(client.Id);
        if (CurrentClient != client || CurrentSection != section) return;
        var versions = rows.Select(t => (t.Id, t.Status, t.History.Count));
        if (section == "Admin")
        {
            if (adminTripsVersion != _adminTripsVersion) return;
            if (versions.SequenceEqual(AdminTrips.Select(t => (t.Id, t.Status, t.History.Count)))) return;
            AdminTrips.Clear();
            foreach (var row in rows) AdminTrips.Add(row);
        }
        else
        {
            if (clientTripsVersion != _clientTripsVersion) return;
            if (versions.SequenceEqual(Trips.Select(t => (t.Id, t.StoredStatus, t.StatusChangeCount)))) return;
            Trips.Clear();
            foreach (var row in rows) Trips.Add(new TripCardViewModel(row));
            HasTrips = Trips.Count > 0;
        }
    }

    private async Task LoadTripsAsync()
    {
        if (CurrentClient is null || IsTripsLoading)
            return;

        IsTripsLoading = true;
        try
        {
            var trips = await _tripRepository.GetByCustomerIdAsync(CurrentClient.Id);
            _clientTripsVersion++;
            Trips.Clear();
            foreach (var trip in trips)
                Trips.Add(new TripCardViewModel(trip));

            HasTrips = Trips.Count > 0;
            if (!HasTrips && string.IsNullOrWhiteSpace(TripMessage))
                SetTripMessage("У вас пока нет поездок. Выберите транспорт и отель, затем оформите бронирование.", false);
        }
        catch
        {
            SetTripMessage("Не удалось загрузить историю поездок. Проверьте подключение к PostgreSQL.", true);
        }
        finally
        {
            IsTripsLoading = false;
        }
    }

    private async Task LoadPaymentMethodsAsync()
    {
        if (CurrentClient is null) return;
        try
        {
            var methods = await _paymentMethodRepository.GetByCustomerIdAsync(CurrentClient.Id);
            PaymentMethods.Clear();
            foreach (var method in methods) PaymentMethods.Add(method);
            PaymentMessage = PaymentMethods.Count == 0 ? "Способы оплаты не добавлены." : string.Empty;
        }
        catch { PaymentMessage = "Не удалось загрузить способы оплаты."; }
    }

    [RelayCommand]
    private async Task AddPaymentMethodAsync()
    {
        if (CurrentClient is null) return;
        var digits = PaymentMaskedNumber.Trim();
        if (string.IsNullOrWhiteSpace(PaymentCardHolder) || digits.Length != 4 || digits.Any(digit => !char.IsAsciiDigit(digit)) ||
            !System.Text.RegularExpressions.Regex.IsMatch(PaymentExpiry, "^(0[1-9]|1[0-2])/[0-9]{2}$"))
        {
            PaymentMessage = "Укажите держателя, последние 4 цифры карты и срок действия в формате MM/YY. Полный номер карты и CVV не вводите.";
            return;
        }
        try
        {
            await _paymentMethodRepository.AddAsync(new PaymentMethod
            {
                CustomerId = CurrentClient.Id,
                CardHolder = PaymentCardHolder.Trim(),
                MaskedCardNumber = "**** **** **** " + digits,
                ExpiryDate = PaymentExpiry.Trim()
            });
            PaymentCardHolder = string.Empty;
            PaymentMaskedNumber = string.Empty;
            PaymentExpiry = string.Empty;
            PaymentMessage = "Способ оплаты добавлен (сохранены только маска и срок действия).";
            await LoadPaymentMethodsAsync();
        }
        catch { PaymentMessage = "Не удалось сохранить способ оплаты."; }
    }

    [RelayCommand]
    private async Task DeletePaymentMethodAsync(PaymentMethod? method)
    {
        if (CurrentClient is null || method is null || method.CustomerId != CurrentClient.Id) return;
        try
        {
            await _paymentMethodRepository.DeleteAsync(method.Id);
            await LoadPaymentMethodsAsync();
            PaymentMessage = "Способ оплаты удалён.";
        }
        catch { PaymentMessage = "Не удалось удалить способ оплаты."; }
    }

    private async Task LoadAdminAsync()
    {
        if (CurrentClient?.IsAdmin != true)
        {
            CurrentSection = "Home";
            AdminMessage = "Доступ разрешён только администраторам.";
            return;
        }

        try
        {
            var clients = await _clientRepository.GetAllAsync();
            var trips = await _tripRepository.GetAllAsync();
            var hotels = await _hotelRepository.GetAllAsync();

            AdminClients.Clear();
            foreach (var client in clients) AdminClients.Add(client);
            _adminTripsVersion++;
            AdminTrips.Clear();
            foreach (var trip in trips) AdminTrips.Add(trip);
            AdminHotels.Clear();
            foreach (var hotel in hotels) AdminHotels.Add(hotel);
            AdminMessage = $"Клиентов: {AdminClients.Count}; поездок: {AdminTrips.Count}; отелей: {AdminHotels.Count}.";
        }
        catch
        {
            AdminMessage = "Не удалось загрузить данные. Проверьте подключение к PostgreSQL.";
        }
    }

    [RelayCommand]
    private void SelectAdminClient(Customer? client)
    {
        SelectedAdminClient = client;
        if (client is null) return;
        AdminClientFirstName = client.FirstName;
        AdminClientLastName = client.LastName;
        AdminClientPhone = client.Phone;
    }

    [RelayCommand]
    private async Task SaveAdminClientAsync()
    {
        if (CurrentClient?.IsAdmin != true || SelectedAdminClient is null) return;
        if (string.IsNullOrWhiteSpace(AdminClientFirstName) || string.IsNullOrWhiteSpace(AdminClientLastName))
        {
            AdminMessage = "Имя и фамилия клиента обязательны.";
            return;
        }
        try
        {
            var client = await _clientRepository.GetByIdAsync(SelectedAdminClient.Id);
            if (client is null) { AdminMessage = "Клиент не найден."; return; }
            client.FirstName = AdminClientFirstName.Trim();
            client.LastName = AdminClientLastName.Trim();
            client.Phone = AdminClientPhone.Trim();
            await _clientRepository.UpdateAsync(client);
            await LoadAdminAsync();
            AdminMessage = "Данные клиента обновлены.";
        }
        catch { AdminMessage = "Не удалось обновить клиента."; }
    }

    [RelayCommand]
    private async Task DeleteAdminClientAsync(Customer? customer)
    {
        if (CurrentClient?.IsAdmin != true || customer is null) return;
        if (customer.Id == CurrentClient.Id)
        {
            AdminMessage = "Нельзя удалить текущую учётную запись администратора.";
            return;
        }
        try
        {
            await _clientRepository.DeleteAsync(customer.Id);
            SelectedAdminClient = null;
            await LoadAdminAsync();
            AdminMessage = "Клиент удалён.";
        }
        catch { AdminMessage = "Нельзя удалить клиента, у которого есть поездки или способы оплаты."; }
    }

    private async Task ConfirmAdminTripAsync(Trip? trip)
    {
        if (CurrentClient?.IsAdmin != true || trip is null) return;
        if (trip.Status != TripStatus.Draft)
        {
            AdminMessage = "Подтвердить можно только поездку со статусом «Черновик».";
            return;
        }

        try
        {
            var storedTrip = await _tripRepository.GetByIdAsync(trip.Id);
            if (storedTrip is null) { AdminMessage = "Поездка не найдена."; return; }
            var result = await _tripService.ChangeStatusAsync(storedTrip.Id, CurrentClient.Id, TripStatus.Confirmed);
            if (!result.Success) { AdminMessage = $"Операция отклонена: {result.ErrorCode}"; await LoadAdminAsync(); return; }
            await LoadAdminAsync();
            AdminMessage = "Бронирование подтверждено.";
        }
        catch { AdminMessage = "Не удалось подтвердить бронирование."; }
    }

    [RelayCommand]
    private async Task SaveAdminHotelAsync()
    {
        if (CurrentClient?.IsAdmin != true) return;
        if (string.IsNullOrWhiteSpace(AdminHotelName) ||
            !int.TryParse(AdminHotelStars, out var stars) || stars is < 3 or > 5 ||
            !decimal.TryParse(AdminHotelPrice, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.CurrentCulture, out var price) || price <= 0)
        {
            AdminMessage = "Укажите название, категорию 3–5 звёзд и положительную цену за ночь.";
            return;
        }

        try
        {
            var category = stars switch
            {
                3 => HotelCategory.ThreeStars,
                4 => HotelCategory.FourStars,
                _ => HotelCategory.FiveStars
            };
            if (SelectedAdminHotel is null)
            {
                await _hotelRepository.AddAsync(new Hotel
                {
                    Id = Guid.NewGuid(), Name = AdminHotelName.Trim(),
                    Category = category, BasePricePerNight = price
                });
                AdminMessage = "Отель добавлен.";
            }
            else
            {
                var hotel = await _hotelRepository.GetWithServicesAsync(SelectedAdminHotel.Id);
                if (hotel is null) { AdminMessage = "Отель не найден."; return; }
                hotel.Name = AdminHotelName.Trim();
                hotel.Category = category;
                hotel.BasePricePerNight = price;
                await _hotelRepository.UpdateAsync(hotel);
                AdminMessage = "Данные отеля обновлены.";
            }
            SelectedAdminHotel = null;
            AdminHotelName = string.Empty;
            await LoadAdminAsync();
        }
        catch { AdminMessage = "Не удалось сохранить отель. Возможно, он уже используется в поездках."; }
    }

    [RelayCommand]
    private void SelectAdminHotel(Hotel? hotel)
    {
        SelectedAdminHotel = hotel;
        if (hotel is null) return;
        AdminHotelName = hotel.Name;
        AdminHotelStars = hotel.Category switch
        {
            HotelCategory.ThreeStars => "3",
            HotelCategory.FourStars => "4",
            _ => "5"
        };
        AdminHotelPrice = hotel.BasePricePerNight.ToString(System.Globalization.CultureInfo.CurrentCulture);
    }

    [RelayCommand]
    private async Task DeleteAdminHotelAsync(Hotel? hotel)
    {
        if (CurrentClient?.IsAdmin != true || hotel is null) return;
        try
        {
            await _hotelRepository.DeleteAsync(hotel.Id);
            SelectedAdminHotel = null;
            await LoadAdminAsync();
            AdminMessage = "Отель удалён.";
        }
        catch { AdminMessage = "Нельзя удалить отель, который используется в бронированиях."; }
    }

    [RelayCommand]
    private async Task BookSelectedTripAsync()
    {
        if (CurrentClient is null)
        {
            SetTripMessage("Сначала войдите в аккаунт.", true);
            return;
        }

        if (SelectedTransport is null)
        {
            SetTripMessage("Сначала выберите транспорт в разделе «Транспорт».", true);
            return;
        }

        if (SelectedHotel is null)
        {
            SetTripMessage("Сначала выберите отель в разделе «Отели».", true);
            return;
        }

        if (Nights < 1 || Nights > 60)
        {
            SetTripMessage("Количество ночей должно быть от 1 до 60.", true);
            return;
        }

        var request = new CreateTripRequest
        {
            ClientId = CurrentClient.Id,
            FlightId = SelectedTransport.Id,
            TransportType = SelectedTransport.Type.ToString(),
            FromCity = SelectedTransport.DepartureCity,
            ToCity = SelectedTransport.ArrivalCity,
            DepartureDate = SelectedTransport.DepartureDate,
            Nights = Nights,
            HotelId = SelectedHotel.Id,
            SelectedServiceIds = SelectedHotel.ServiceDetails
                .Where(service => service.IsSelected)
                .Select(service => service.Id)
                .ToArray()
        };

        IsBusy = true;
        try
        {
            var result = await _tripService.CreateAsync(request);
            if (!result.Success)
            {
                var message = result.ErrorCode switch
                {
                    "INVALID_DEPARTURE_DATE" => "Дата отправления уже прошла.",
                    "INVALID_NIGHTS" => "Количество ночей должно быть от 1 до 60.",
                    "CLIENT_NOT_FOUND" => "Профиль клиента не найден.",
                    "TRANSPORT_NOT_FOUND" => "Выбранный транспорт больше недоступен.",
                    "HOTEL_NOT_FOUND" => "Выбранный отель больше недоступен.",
                    "FROM_CITY_NOT_FOUND" => "Не удалось найти город отправления.",
                    "TO_CITY_NOT_FOUND" => "Не удалось найти город назначения.",
                    "EXTERNAL_SERVICE_UNAVAILABLE" or "REQUEST_TIMEOUT" =>
                        "Сервис расчёта расстояния временно недоступен.",
                    _ => $"Не удалось оформить поездку. Код: {result.ErrorCode ?? "UNKNOWN"}"
                };
                SetTripMessage(message, true);
                return;
            }

            SetTripMessage("Поездка успешно сохранена со статусом «Черновик».", false);
            await LoadTripsAsync();
        }
        catch
        {
            SetTripMessage("Ошибка оформления поездки. Проверьте подключение к базе данных и сервису маршрутов.", true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CancelTripAsync(TripCardViewModel? trip)
    {
        if (trip is null || CurrentClient is null)
            return;

        try
        {
            var result = await _tripService.CancelAsync(trip.Id, CurrentClient.Id);
            if (!result.Success)
            {
                SetTripMessage(result.ErrorCode == "TRIP_CANNOT_BE_CANCELLED"
                    ? "Эту поездку уже нельзя отменить."
                    : "Не удалось отменить поездку.", true);
                return;
            }

            SetTripMessage("Поездка отменена.", false);
            await LoadTripsAsync();
        }
        catch
        {
            SetTripMessage("Не удалось отменить поездку. Проверьте подключение к базе данных.", true);
        }
    }

    [RelayCommand]
    private async Task PayTripAsync(TripCardViewModel? tripCard)
    {
        if (CurrentClient is null || tripCard is null)
            return;

        try
        {
            var trip = await _tripRepository.GetByIdAsync(tripCard.Id);
            if (trip is null || trip.CustomerId != CurrentClient.Id)
            {
                SetTripMessage("Бронирование не найдено.", true);
                return;
            }

            if (trip.Status != TripStatus.Confirmed)
            {
                SetTripMessage("Оплатить можно только подтверждённое бронирование.", true);
                return;
            }

            // Учебная имитация оплаты: банковский платёж не выполняется.
            var result = await _tripService.ChangeStatusAsync(trip.Id, CurrentClient.Id, TripStatus.PaymentPending);
            if (!result.Success) { SetTripMessage($"Операция отклонена: {result.ErrorCode}", true); await LoadTripsAsync(); return; }
            SetTripMessage("Оплата отправлена на подтверждение администратора (учебный режим).", false);
            await LoadTripsAsync();
        }
        catch
        {
            SetTripMessage("Не удалось обновить статус оплаты. Проверьте подключение к PostgreSQL.", true);
        }
    }

    [RelayCommand]
    private Task ConfirmAdminTripOrPaymentAsync(Trip? trip) =>
        trip?.Status == TripStatus.Draft
            ? ConfirmAdminTripAsync(trip)
            : UpdateAdminTripPaymentAsync(trip, reversePayment: false);

    [RelayCommand]
    private Task CancelAdminTripPaymentAsync(Trip? trip) =>
        UpdateAdminTripPaymentAsync(trip, reversePayment: true);

    private async Task UpdateAdminTripPaymentAsync(Trip? trip, bool reversePayment)
    {
        var expectedStatus = reversePayment ? TripStatus.Paid : TripStatus.PaymentPending;
        if (CurrentClient is not { IsAdmin: true } actor || trip?.Status != expectedStatus)
            return;
        if (reversePayment && System.Windows.MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            "Отменить оплату и вернуть заказ в статус «Подтверждена»?",
            "Отмена оплаты", System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes)
            return;

        try
        {
            var result = reversePayment
                ? await _tripService.ReversePaymentAsync(trip.Id, actor.Id)
                : await _tripService.ChangeStatusAsync(trip.Id, actor.Id, TripStatus.Paid);
            await LoadAdminAsync();
            AdminMessage = !result.Success
                ? "Не удалось изменить оплату. Проверьте текущий статус заказа."
                : reversePayment
                    ? "Оплата отменена. Заказ снова подтверждён."
                    : "Бронирование отмечено как оплаченное (учебная операция).";
        }
        catch (Exception)
        {
            AdminMessage = "Не удалось сохранить изменение оплаты. Проверьте подключение к базе.";
        }
    }

    [RelayCommand]
    private async Task CancelAdminTripAsync(Trip? trip)
    {
        if (CurrentClient is not { IsAdmin: true } actor || trip is null)
            return;

        if (!TripStatusRules.CanTransition(trip.Status, TripStatus.Cancelled))
        {
            AdminMessage = "Отменить можно черновик или подтверждённое бронирование.";
            return;
        }

        var reason = Microsoft.VisualBasic.Interaction.InputBox(
            $"Укажите причину отмены поездки {trip.FromCity} — {trip.ToCity} (до 500 символов).",
            "Отмена заказа").Trim();
        if (reason.Length == 0) return;
        if (reason.Length > 500)
        {
            AdminMessage = "Сократите комментарий до 500 символов.";
            return;
        }

        try
        {
            var storedTrip = await _tripRepository.GetByIdAsync(trip.Id);
            if (storedTrip is null)
            {
                AdminMessage = "Бронирование не найдено.";
                return;
            }

            var result = await _tripService.ChangeStatusAsync(storedTrip.Id, actor.Id, TripStatus.Cancelled, reason: reason);
            if (!result.Success) { AdminMessage = $"Операция отклонена: {result.ErrorCode}"; await LoadAdminAsync(); return; }
            await LoadAdminAsync();
            AdminMessage = "Бронирование отменено.";
        }
        catch
        {
            AdminMessage = "Не удалось отменить бронирование.";
        }
    }

    public async Task<OperationResult> ChangePasswordAsync(string currentPassword, string newPassword, string confirmation)
    {
        if (CurrentClient is not { } client)
            return new(false, "ACCESS_DENIED");

        try
        {
            var result = await _authService.ChangePasswordAsync(client.Id, currentPassword, newPassword, confirmation);
            if (result.Success)
                ProfileMessage = "Пароль изменён.";
            return result;
        }
        catch (Exception)
        {
            return new(false, "SERVER_ERROR");
        }
    }

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        if (CurrentClient is null)
        {
            ProfileMessage = "Сначала войдите в аккаунт.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ProfileFirstName) ||
            string.IsNullOrWhiteSpace(ProfileLastName))
        {
            ProfileMessage = "Укажите имя и фамилию.";
            return;
        }

        try
        {
            var customer = await _clientRepository.GetByIdAsync(CurrentClient.Id);
            if (customer is null)
            {
                ProfileMessage = "Профиль не найден.";
                return;
            }

            customer.FirstName = ProfileFirstName.Trim();
            customer.LastName = ProfileLastName.Trim();
            customer.MiddleName = ProfileMiddleName.Trim();
            customer.Phone = ProfilePhone.Trim();
            customer.PassportNumber = ProfilePassportNumber.Trim();
            await _clientRepository.UpdateAsync(customer);

            CurrentClient = CurrentClient with
            {
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                MiddleName = customer.MiddleName,
                Phone = customer.Phone,
                PassportNumber = customer.PassportNumber
            };
            ProfileMessage = "Данные профиля сохранены.";
        }
        catch
        {
            ProfileMessage = "Не удалось сохранить профиль. Проверьте подключение к базе данных.";
        }
    }

    private void SetTripMessage(string message, bool isError)
    {
        TripMessage = message;
        IsTripError = isError;
    }

    // Выход из аккаунта

    [RelayCommand]
    private void Logout()
    {
        CurrentClient = null;
        SelectedHotel = null;
        SelectedTransport = null;
        Nights = 3;
        ReturnDate = DateTime.Today.AddDays(3);
        Trips.Clear();
        PaymentMethods.Clear();
        PaymentMessage = string.Empty;
        AdminClients.Clear();
        AdminTrips.Clear();
        AdminHotels.Clear();
        SelectedAdminHotel = null;
        SelectedAdminClient = null;
        AdminMessage = string.Empty;
        TripMessage = string.Empty;
        ProfileMessage = string.Empty;

        IsAuthenticated = false;
        CurrentSection = "Home";

        Email = string.Empty;
        Password = string.Empty;
        StatusMessage = string.Empty;
        IsError = false;
        IsLoginMode = true;
    }

    // Авторизация и регистрация

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            ShowError("Введите адрес электронной почты.");
            return;
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            ShowError("Введите пароль.");
            return;
        }

        IsBusy = true;
        StatusMessage = string.Empty;

        try
        {
            if (IsLoginMode)
            {
                await LoginAsync();
            }
            else
            {
                await RegisterAsync();
            }
        }
        catch (Exception)
        {
            ShowError(
                "Не удалось выполнить запрос. " +
                "Проверьте подключение к базе данных.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoginAsync()
    {
        var result = await _authService.LoginAsync(
            new LoginRequest(Email, Password));

        if (!result.Success || result.Client is null)
        {
            ShowError("Неверный адрес электронной почты или пароль.");
            return;
        }

        CurrentClient = result.Client;
        ProfileFirstName = result.Client.FirstName;
        ProfileLastName = result.Client.LastName;
        ProfileMiddleName = result.Client.MiddleName;
        ProfilePhone = result.Client.Phone;
        ProfilePassportNumber = result.Client.PassportNumber;

        SelectedHotel = null;
        SelectedTransport = null;

        CurrentSection = "Home";
        IsAuthenticated = true;
        IsError = false;
        StatusMessage = string.Empty;
    }

    private async Task RegisterAsync()
    {
        if (!string.Equals(Password, PasswordConfirmation, StringComparison.Ordinal))
        {
            ShowError("Пароли не совпадают.");
            return;
        }
        var result = await _authService.RegisterAsync(
            new RegisterRequest(Email, Password));

        if (!result.Success)
        {
            string message = result.ErrorCode switch
            {
                "INVALID_EMAIL" =>
                    "Укажите корректный адрес электронной почты.",

                "INVALID_PASSWORD" =>
                    "Пароль должен содержать не менее 8 символов.",

                "EMAIL_ALREADY_EXISTS" =>
                    "Аккаунт с таким адресом уже существует.",

                _ =>
                    "Не удалось зарегистрировать аккаунт."
            };

            ShowError(message);
            return;
        }

        Password = string.Empty;
        PasswordConfirmation = string.Empty;
        IsLoginMode = true;
        IsError = false;

        StatusMessage =
            "Регистрация прошла успешно. Теперь войдите в аккаунт.";
    }

    private void ShowError(string message)
    {
        IsError = true;
        StatusMessage = message;
    }
}
