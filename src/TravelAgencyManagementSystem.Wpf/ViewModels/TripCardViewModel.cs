using System.Globalization;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public sealed class TripCardViewModel
{
    public TripCardViewModel(Trip trip)
    {
        StoredStatus = trip.Status;
        StatusChangeCount = trip.History.Count;
        Id = trip.Id;
        Route = $"{trip.FromCity} — {trip.ToCity}";
        TransportName = trip.Transport?.Type switch
        {
            TransportType.Plane => "Самолёт",
            TransportType.Train => "Поезд",
            TransportType.Bus => "Автобус",
            TransportType.Ship => "Корабль",
            _ => trip.TransportType.ToString()
        };
        HotelName = trip.Hotel?.Name ?? "Отель";
        DepartureDate = trip.DepartureDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        var checkIn = trip.CheckInDate ?? DateOnly.FromDateTime(trip.DepartureDate);
        ReturnDate = checkIn.AddDays(trip.Nights).ToString("dd.MM.yyyy");
        Nights = trip.Nights;
        TransportPrice = trip.TransportPrice.ToString("N2", CultureInfo.CurrentCulture) + " ₽";
        var services = trip.SelectedServices.Sum(item => item.PriceAtBooking);
        var accommodation = trip.HotelPrice - services;
        AccommodationPrice = accommodation.ToString("N2", CultureInfo.CurrentCulture) + " ₽";
        ServicesPrice = services.ToString("N2", CultureInfo.CurrentCulture) + " ₽";
        HotelPrice = trip.HotelPrice.ToString("N2", CultureInfo.CurrentCulture) + " ₽";
        SelectedServices = trip.SelectedServices.Count == 0
            ? "Дополнительные услуги не выбраны"
            : string.Join(", ", trip.SelectedServices
                .Select(item => item.HotelService?.Name ?? "Услуга отеля"));
        TotalPrice = trip.TotalPrice.ToString("N2", CultureInfo.CurrentCulture) + " ₽";
        Status = trip.Status switch
        {
            TripStatus.Draft => "Черновик",
            TripStatus.Confirmed => "Подтверждена",
            TripStatus.PaymentPending => "Оплата ожидает подтверждения",
            TripStatus.Paid => "Оплачена",
            TripStatus.Rejected => "Отклонена",
            TripStatus.Cancelled => "Отменена",
            _ => trip.Status.ToString()
        };
        if (trip.PaidAtUtc is { } paidAtUtc)
            PaidAtText = $"Оплата подтверждена {paidAtUtc.ToLocalTime():dd.MM.yyyy HH:mm}";
        CanCancel = TripStatusRules.CanTransition(trip.Status, TripStatus.Cancelled);
        CanPay = trip.Status == TripStatus.Confirmed;
    }

    public TripStatus StoredStatus { get; }
    internal int StatusChangeCount { get; }
    public Guid Id { get; }
    public string Route { get; }
    public string TransportName { get; }
    public string HotelName { get; }
    public string DepartureDate { get; }
    public string ReturnDate { get; }
    public int Nights { get; }
    public string TransportPrice { get; }
    public string AccommodationPrice { get; }
    public string ServicesPrice { get; }
    public string SelectedServices { get; }
    public string HotelPrice { get; }
    public string TotalPrice { get; }
    public string Status { get; }
    public string? PaidAtText { get; }
    public bool CanCancel { get; }
    public bool CanPay { get; }
}
