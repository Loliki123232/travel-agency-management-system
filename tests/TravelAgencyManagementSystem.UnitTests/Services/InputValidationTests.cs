using TravelAgencyManagementSystem.Domain;

namespace TravelAgencyManagementSystem.UnitTests.Services;

public class InputValidationTests
{
    [Theory]
    [InlineData("+7 (916) 234-56-78", true)]
    [InlineData("8 916 234 56 78", true)]
    [InlineData("+44 20 7946 0958", true)]
    [InlineData("1234567890", false)]
    [InlineData("+7 999 999 99 99", false)]
    [InlineData("+7 (916 234-56-78", false)]
    [InlineData("позвоните 123", false)]
    public void PhoneRequiresAValidFormat(string value, bool expected) =>
        Assert.Equal(expected, InputValidation.IsPhone(value));

    [Theory]
    [InlineData("45 08 123456", true)]
    [InlineData("4508123456", true)]
    [InlineData("45 123456", false)]
    [InlineData("4508000000", false)]
    [InlineData("1111111111", false)]
    [InlineData("АА 123456", false)]
    public void PassportRequiresFourSeriesAndSixNumberDigits(string value, bool expected) =>
        Assert.Equal(expected, InputValidation.IsPassportNumber(value));

    [Theory]
    [InlineData("Анна-Мария", true)]
    [InlineData("O’Connor", true)]
    [InlineData("Анна 123", false)]
    [InlineData("???", false)]
    public void PersonalNamesRequireLetters(string value, bool expected) =>
        Assert.Equal(expected, InputValidation.IsPersonName(value));

    [Theory]
    [InlineData("1200,50", true)]
    [InlineData("1200.50", true)]
    [InlineData("0", false)]
    [InlineData("99.999", false)]
    [InlineData("999999999", false)]
    [InlineData("1e2", false)]
    public void PricesRequireValidMoneyAmounts(string value, bool expected) =>
        Assert.Equal(expected, InputValidation.TryMoney(value, allowZero: false, out _));

    [Theory]
    [InlineData("11/26", false)]
    [InlineData("12/26", true)]
    [InlineData("01/27", true)]
    [InlineData("13/27", false)]
    [InlineData("01/99", false)]
    public void CardExpiryMustBeCurrentAndPlausible(string value, bool expected) =>
        Assert.Equal(expected, InputValidation.IsCardExpiry(value, new DateTime(2026, 12, 9)));
}
