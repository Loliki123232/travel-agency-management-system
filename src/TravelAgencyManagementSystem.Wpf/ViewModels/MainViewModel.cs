
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IHotelRepository _hotelRepository;
    private readonly ITransportRepository _transportRepository;

    public MainViewModel(
        IAuthService authService,
        IHotelRepository hotelRepository,
        ITransportRepository transportRepository)
    {
        _authService = authService;
        _hotelRepository = hotelRepository;
        _transportRepository = transportRepository;
    }

    [ObservableProperty]
    private string _title = "Travel Agency Management System";

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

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
        _ => "Главная"
    };

    public string CurrentSectionDescription => CurrentSection switch
    {
        "Home" => "Обзор вашего туристического кабинета.",
        "Hotels" => "Выбирайте отели и дополнительные услуги.",
        "Transport" => "Выбирайте транспорт и подходящие рейсы.",
        "Trips" => "Здесь будут отображаться ваши поездки.",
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
        if (section is not ("Home" or "Hotels" or "Transport" or "Trips"))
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
    }

    // Загрузка отелей

    private async Task LoadHotelsAsync()
    {
        if (IsHotelsLoading)
        {
            return;
        }

        IsHotelsLoading = true;
        HotelCatalogMessage = "Загружаем каталог отелей...";

        try
        {
            var hotels = await _hotelRepository.GetAllAsync();

            SelectedHotel = null;
            Hotels.Clear();

            foreach (var hotel in hotels)
            {
                Hotels.Add(new HotelCardViewModel(hotel));
            }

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
        if (IsTransportsLoading)
        {
            return;
        }

        IsTransportsLoading = true;
        TransportCatalogMessage = "Загружаем доступный транспорт...";

        try
        {
            var transports = await _transportRepository.FindAsync();

            SelectedTransport = null;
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

    // Выход из аккаунта

    [RelayCommand]
    private void Logout()
    {
        CurrentClient = null;
        SelectedHotel = null;
        SelectedTransport = null;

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

        SelectedHotel = null;
        SelectedTransport = null;

        CurrentSection = "Home";
        IsAuthenticated = true;
        IsError = false;
        StatusMessage = string.Empty;
    }

    private async Task RegisterAsync()
    {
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
