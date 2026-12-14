
using System.ComponentModel;
using System.IO;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using TravelAgencyManagementSystem.Wpf.Controls;
using TravelAgencyManagementSystem.Wpf.ViewModels;

namespace TravelAgencyManagementSystem.Wpf;

public partial class MainWindow : Window
{
    private readonly System.Windows.Threading.DispatcherTimer _refresh = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly MainViewModel _viewModel;
    private readonly AgencyApiClient _passwordReset;

    public MainWindow(MainViewModel viewModel, AgencyApiClient passwordReset)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _passwordReset = passwordReset;
        DataContext = viewModel;
        _refresh.Tick += RefreshOrders;
        Loaded += (_, _) => _refresh.Start();
        Closed += (_, _) => _refresh.Stop();

        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
    }

    private async void RefreshOrders(object? sender, EventArgs e)
    {
        _refresh.Stop();
        try
        {
            await _viewModel.RefreshVisibleOrdersAsync();
        }
        catch (Exception)
        {
            if (_viewModel.CurrentSection == "Admin") _viewModel.AdminMessage = "Не удалось обновить заказы.";
            if (_viewModel.CurrentSection == "Trips") _viewModel.TripMessage = "Не удалось обновить заказы.";
        }
        finally
        {
            if (IsLoaded) _refresh.Start();
        }
    }

    private void PasswordInput_OnPasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is PasswordEntry passwordInput)
        {
            _viewModel.Password = passwordInput.Password;
        }
    }

    private void PasswordConfirmation_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && sender is PasswordEntry passwordInput)
            viewModel.PasswordConfirmation = passwordInput.Password;
    }

    private void ResetPassword_OnClick(object sender, RoutedEventArgs e)
    {
        var dialog = new PasswordResetWindow(_passwordReset, _viewModel.Email) { Owner = this };
        dialog.ShowDialog();
    }

    private void ChangePassword_OnClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ChangePasswordWindow(_viewModel) { Owner = this };
        dialog.ShowDialog();
    }

    private void SwitchModeButton_OnClick(
        object sender,
        RoutedEventArgs e)
    {
        PasswordInput.Clear();
        PasswordConfirmationInput.Clear();
    }

    private void ViewModel_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.PasswordConfirmation) &&
            string.IsNullOrEmpty(_viewModel.PasswordConfirmation) &&
            !string.IsNullOrEmpty(PasswordConfirmationInput.Password))
            PasswordConfirmationInput.Clear();

        if (e.PropertyName == nameof(MainViewModel.Password) &&
            string.IsNullOrEmpty(_viewModel.Password) &&
            !string.IsNullOrEmpty(PasswordInput.Password))
        {
            PasswordInput.Clear();
        }
    }

    private async void ExportTripsButton_OnClick(
        object sender,
        RoutedEventArgs e)
    {
        if (_viewModel.Trips.Count == 0)
        {
            MessageBox.Show(
                "История поездок пока пуста.",
                "Экспорт",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить историю поездок",
            Filter = "CSV-файл (*.csv)|*.csv",
            FileName = "MyTrips.csv",
            DefaultExt = ".csv",
            AddExtension = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        static string Escape(string? value)
        {
            var text = value ?? string.Empty;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        var builder = new StringBuilder();
        builder.AppendLine("Маршрут;Транспорт;Отель;Дата отправления;Ночей;Стоимость;Статус");

        foreach (var trip in _viewModel.Trips)
        {
            builder.AppendLine(string.Join(";",
                Escape(trip.Route),
                Escape(trip.TransportName),
                Escape(trip.HotelName),
                Escape(trip.DepartureDate),
                trip.Nights,
                Escape(trip.TotalPrice),
                Escape(trip.Status)));
        }

        try
        {
            await File.WriteAllTextAsync(
                dialog.FileName,
                builder.ToString(),
                new UTF8Encoding(true));

            MessageBox.Show(
                "История поездок успешно экспортирована.",
                "Экспорт завершён",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (IOException)
        {
            MessageBox.Show(
                "Не удалось сохранить файл. Проверьте доступ к выбранной папке.",
                "Ошибка экспорта",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show(
                "Нет разрешения на запись в выбранную папку.",
                "Ошибка экспорта",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }


    private async void ExportTripsExcelButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Trips.Count == 0)
        {
            MessageBox.Show("История поездок пока пуста.", "Экспорт",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить историю поездок в Excel",
            Filter = "Книга Excel (*.xlsx)|*.xlsx",
            FileName = "MyTrips.xlsx",
            DefaultExt = ".xlsx",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            var exportRows = _viewModel.Trips.ToArray();
            await Task.Run(() => CreateExcelWorkbook(dialog.FileName, exportRows));
            MessageBox.Show("Файл Excel успешно создан.", "Экспорт завершён",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show("Не удалось создать файл Excel: " + ex.Message, "Ошибка экспорта",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }


    private async void ExportAdminTripsCsvButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.CurrentClient?.IsAdmin != true) return;
        if (_viewModel.AdminTrips.Count == 0)
        {
            MessageBox.Show("В системе пока нет поездок.", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new SaveFileDialog { Title = "Экспорт всех поездок", Filter = "CSV (*.csv)|*.csv", FileName = "AllTrips.csv", DefaultExt = ".csv", AddExtension = true };
        if (dialog.ShowDialog(this) != true) return;
        static string EscapeCsv(string? value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        var builder = new StringBuilder();
        builder.AppendLine("ID клиента;Маршрут;Транспорт;Отель;Дата;Ночей;Стоимость;Статус");
        foreach (var trip in _viewModel.AdminTrips)
        {
            var card = new TripCardViewModel(trip);
            builder.AppendLine(string.Join(";", trip.CustomerId, EscapeCsv(card.Route), EscapeCsv(card.TransportName), EscapeCsv(card.HotelName), EscapeCsv(card.DepartureDate), card.Nights, EscapeCsv(card.TotalPrice), EscapeCsv(card.Status)));
        }
        try
        {
            await File.WriteAllTextAsync(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
            MessageBox.Show("Экспорт завершён.", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Не удалось сохранить CSV: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportAdminTripsExcelButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.CurrentClient?.IsAdmin != true) return;
        if (_viewModel.AdminTrips.Count == 0)
        {
            MessageBox.Show("В системе пока нет поездок.", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new SaveFileDialog { Title = "Экспорт всех поездок в Excel", Filter = "Excel (*.xlsx)|*.xlsx", FileName = "AllTrips.xlsx", DefaultExt = ".xlsx", AddExtension = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var rows = _viewModel.AdminTrips.Select(trip => new TripCardViewModel(trip)).ToArray();
            await Task.Run(() => CreateExcelWorkbook(dialog.FileName, rows));
            MessageBox.Show("Экспорт Excel завершён.", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show("Не удалось создать Excel: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void CreateExcelWorkbook(string path, System.Collections.Generic.IEnumerable<TripCardViewModel> trips)
    {
        XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace packageRel = "http://schemas.openxmlformats.org/package/2006/relationships";
        XNamespace content = "http://schemas.openxmlformats.org/package/2006/content-types";

        static XElement TextCell(XNamespace ns, string reference, string value) =>
            new(ns + "c", new XAttribute("r", reference), new XAttribute("t", "inlineStr"),
                new XElement(ns + "is", new XElement(ns + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), value ?? string.Empty)));

        var rows = new System.Collections.Generic.List<XElement>();
        var headers = new[] { "Маршрут", "Транспорт", "Отель", "Дата отправления", "Ночей", "Стоимость", "Статус" };
        rows.Add(new XElement(main + "row", new XAttribute("r", 1), headers.Select((v, i) => TextCell(main, ColumnName(i + 1) + "1", v))));
        var rowNumber = 2;
        foreach (var trip in trips)
        {
            var cells = new XElement(main + "row", new XAttribute("r", rowNumber),
                TextCell(main, "A" + rowNumber, trip.Route),
                TextCell(main, "B" + rowNumber, trip.TransportName),
                TextCell(main, "C" + rowNumber, trip.HotelName),
                TextCell(main, "D" + rowNumber, trip.DepartureDate),
                new XElement(main + "c", new XAttribute("r", "E" + rowNumber), new XElement(main + "v", trip.Nights)),
                TextCell(main, "F" + rowNumber, trip.TotalPrice),
                TextCell(main, "G" + rowNumber, trip.Status));
            rows.Add(cells);
            rowNumber++;
        }

        var worksheet = new XDocument(new XElement(main + "worksheet",
            new XAttribute(XNamespace.Xmlns + "r", rel),
            new XElement(main + "sheetData", rows)));
        using var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
        WriteXml(archive, "[Content_Types].xml", new XDocument(new XElement(content + "Types",
            new XElement(content + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(content + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
            new XElement(content + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
            new XElement(content + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")))));
        WriteXml(archive, "_rels/.rels", new XDocument(new XElement(packageRel + "Relationships",
            new XElement(packageRel + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"), new XAttribute("Target", "xl/workbook.xml")))));
        WriteXml(archive, "xl/workbook.xml", new XDocument(new XElement(main + "workbook",
            new XAttribute(XNamespace.Xmlns + "r", rel),
            new XElement(main + "sheets", new XElement(main + "sheet", new XAttribute("name", "Поездки"), new XAttribute("sheetId", 1), new XAttribute(rel + "id", "rId1"))))));
        WriteXml(archive, "xl/_rels/workbook.xml.rels", new XDocument(new XElement(packageRel + "Relationships",
            new XElement(packageRel + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"), new XAttribute("Target", "worksheets/sheet1.xml")))));
        WriteXml(archive, "xl/worksheets/sheet1.xml", worksheet);
    }

    private static string ColumnName(int column)
    {
        var name = string.Empty;
        while (column > 0) { var remainder = (column - 1) % 26; name = (char)('A' + remainder) + name; column = (column - 1) / 26; }
        return name;
    }

    private static void WriteXml(ZipArchive archive, string entryName, XDocument document)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var output = entry.Open();
        using var writer = new StreamWriter(output, new UTF8Encoding(false));
        document.Save(writer);
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        base.OnClosed(e);
    }
}
