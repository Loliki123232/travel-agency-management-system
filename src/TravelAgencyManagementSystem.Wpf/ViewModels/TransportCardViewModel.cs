
using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class TransportCardViewModel : ObservableObject
{
    public TransportCardViewModel(Transport transport)
    {
        Id = transport.Id;
        Type = transport.Type;
        DepartureCity = transport.DepartureCity;
        ArrivalCity = transport.ArrivalCity;
        DepartureDate = transport.DepartureDate;
        ArrivalDate = transport.ArrivalDate;
        PricePerKilometer = transport.PricePerKilometer;
    }

    public Guid Id { get; }

    public TransportType Type { get; }

    public string TypeName => Type switch
    {
        TransportType.Plane => "Самолёт",
        TransportType.Train => "Поезд",
        TransportType.Bus => "Автобус",
        TransportType.Ship => "Корабль",
        _ => "Транспорт"
    };

    public string TypeIcon => Type switch
    {
        TransportType.Plane => "✈",
        TransportType.Train => "🚆",
        TransportType.Bus => "🚌",
        TransportType.Ship => "🚢",
        _ => "🚍"
    };

    public string DepartureCity { get; }

    public string ArrivalCity { get; }

    public DateTime DepartureDate { get; }

    public DateTime ArrivalDate { get; }

    public decimal PricePerKilometer { get; }

    public string Route => $"{DepartureCity} — {ArrivalCity}";

    public string DepartureDateText =>
        DepartureDate.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");

    public string ArrivalDateText =>
        ArrivalDate.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");

    public string PriceText =>
        $"{PricePerKilometer:N2} ₽ / км";

    public string DurationText
    {
        get
        {
            var duration = ArrivalDate - DepartureDate;

            if (duration.TotalMinutes < 0)
            {
                return "Время не указано";
            }

            if (duration.TotalDays >= 1)
            {
                return $"{(int)duration.TotalDays} дн. {duration.Hours} ч.";
            }

            return $"{(int)duration.TotalHours} ч. {duration.Minutes} мин.";
        }
    }

    [ObservableProperty]
    private bool _isSelected;
}
