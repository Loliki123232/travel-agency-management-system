using TravelAgencyManagementSystem.Domain.Enums;
using TravelAgencyManagementSystem.Services.Interfaces;

namespace TravelAgencyManagementSystem.Services.Services;

public class TransportPricingService : ITransportPricingService
{
    public decimal CalculateAtRate(decimal pricePerKilometer, double distanceKm)
    {
        if (pricePerKilometer <= 0)
            throw new ArgumentOutOfRangeException(nameof(pricePerKilometer));
        if (!double.IsFinite(distanceKm) || distanceKm <= 0 || distanceKm > (double)decimal.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(distanceKm));

        return decimal.Round(pricePerKilometer * Convert.ToDecimal(distanceKm), 2, MidpointRounding.AwayFromZero);
    }

    public decimal Calculate(
        TransportType transportType,
        double distanceKm)
    {
        if (double.IsNaN(distanceKm) ||
            double.IsInfinity(distanceKm) ||
            distanceKm <= 0 ||
            distanceKm > (double)decimal.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(distanceKm),
                "Расстояние должно быть положительным числом.");
        }

        decimal pricePerKilometer = transportType switch
        {
            TransportType.Plane =>
                distanceKm <= 2000 ? 6.0m : 4.5m,

            TransportType.Train =>
                distanceKm <= 2000 ? 2.5m : 1.5m,

            TransportType.Bus =>
                4.0m,

            TransportType.Ship =>
                distanceKm <= 2000 ? 4.0m : 3.5m,

            _ => throw new ArgumentOutOfRangeException(
                nameof(transportType),
                "Неизвестный тип транспорта.")
        };

        return Convert.ToDecimal(distanceKm) * pricePerKilometer;
    }
}