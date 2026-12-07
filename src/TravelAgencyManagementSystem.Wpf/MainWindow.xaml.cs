
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using TravelAgencyManagementSystem.Wpf.ViewModels;

namespace TravelAgencyManagementSystem.Wpf;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;

        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
    }

    private void PasswordBox_OnPasswordChanged(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is PasswordBox passwordBox)
        {
            _viewModel.Password = passwordBox.Password;
        }
    }

    private void SwitchModeButton_OnClick(
        object sender,
        RoutedEventArgs e)
    {
        PasswordInput.Clear();
    }

    private void ViewModel_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Password) &&
            string.IsNullOrEmpty(_viewModel.Password) &&
            !string.IsNullOrEmpty(PasswordInput.Password))
        {
            PasswordInput.Clear();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        base.OnClosed(e);
    }
}
