using CommunityToolkit.Mvvm.ComponentModel;

namespace TravelAgencyManagementSystem.Wpf.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _title = "Travel Agency Management System";
}