using System.Globalization;
using System.Text.RegularExpressions;

namespace TravelAgencyManagementSystem.Domain;

public static partial class InputValidation
{
    private const decimal MaximumMoney = 99_999_999.99m;

    public static bool IsPersonName(string? value, int maxLength = 100) =>
        value?.Trim() is { } name && name.Length <= maxLength && PersonNamePattern().IsMatch(name);

    public static bool IsPhone(string? value)
    {
        if (value?.Trim() is not { Length: > 0 and <= 30 } phone || !PhonePattern().IsMatch(phone))
            return false;

        var digits = new string(phone.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 11 && digits[0] is '7' or '8' && (!phone.StartsWith('+') || digits[0] == '7'))
            return digits[1] != '0' && digits[1..].Distinct().Count() > 1;

        return phone.StartsWith('+') && digits.Length is >= 8 and <= 15 && digits[0] is not ('0' or '7') &&
            digits.Distinct().Count() > 1;
    }

    public static bool IsPassportNumber(string? value)
    {
        if (value?.Trim() is not { Length: > 0 and <= 50 } passport || !PassportPattern().IsMatch(passport))
            return false;
        var digits = new string(passport.Where(char.IsAsciiDigit).ToArray());
        return digits[..4] != "0000" && digits[4..] != "000000" && digits.Distinct().Count() > 1;
    }

    public static bool IsCatalogLabel(string? value, int maxLength) =>
        value?.Trim() is { } name && name.Length <= maxLength && name.Any(char.IsLetter) && !name.Any(char.IsControl);

    public static bool IsCity(string? value) =>
        IsCatalogLabel(value, 100) && CityPattern().IsMatch(value!.Trim());

    public static bool TryMoney(string? value, bool allowZero, out decimal amount) =>
        TryNumber(value, out amount) && amount >= 0 && (allowZero || amount > 0) &&
        amount <= MaximumMoney && decimal.Round(amount, 2) == amount;

    public static bool TryDistance(string? value, out double kilometers)
    {
        var valid = TryNumber(value, out var amount) && amount is > 0 and <= 100_000;
        kilometers = valid ? (double)amount : 0;
        return valid;
    }

    public static bool IsCardSuffix(string? value) =>
        value?.Trim() is { Length: 4 } digits && digits.All(char.IsAsciiDigit);

    public static bool IsCardExpiry(string? value, DateTime today)
    {
        if (value?.Trim() is not { Length: 5 } expiry || !CardExpiryPattern().IsMatch(expiry))
            return false;
        var month = int.Parse(expiry.AsSpan(0, 2), CultureInfo.InvariantCulture);
        var year = today.Year / 100 * 100 + int.Parse(expiry.AsSpan(3, 2), CultureInfo.InvariantCulture);
        if (year < today.Year - 20)
            year += 100;
        return month is >= 1 and <= 12 && year <= today.Year + 20 &&
            (year > today.Year || year == today.Year && month >= today.Month);
    }

    private static bool TryNumber(string? value, out decimal result) =>
        decimal.TryParse(value?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out result);

    [GeneratedRegex(@"^\p{L}[\p{L}\p{M}]*(?:[ ’'-]\p{L}[\p{L}\p{M}]*)*$")]
    private static partial Regex PersonNamePattern();

    [GeneratedRegex(@"^\+?[0-9]+(?:[ -][0-9]+)*(?:[ -]?\([0-9]{2,5}\)[ -]?[0-9]+(?:[ -][0-9]+)*)?$")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"^(?:[0-9]{4}|[0-9]{2} [0-9]{2})[ -]?[0-9]{6}$")]
    private static partial Regex PassportPattern();

    [GeneratedRegex(@"^[\p{L}\p{M}\p{N} .,'’()-]+$")]
    private static partial Regex CityPattern();

    [GeneratedRegex(@"^[0-9]{2}/[0-9]{2}$")]
    private static partial Regex CardExpiryPattern();
}
