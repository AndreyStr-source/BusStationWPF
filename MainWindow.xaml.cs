using System.Windows;
using BusStationWPF.Services;
using BusStationWPF.ViewModels;

namespace BusStationWPF
{
    public partial class MainWindow : Window
    {
        public MainWindow() : this("admin", "ADMIN") { }

        public MainWindow(string login, string role)
        {
            InitializeComponent();
            DataContext = new MainViewModel(new BusStationService(), login, role);
        }
    }
}