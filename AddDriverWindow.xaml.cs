using System.Windows;
using BusStationWPF.Services;
using BusStationWPF.ViewModels;

namespace BusStationWPF
{
    public partial class AddDriverWindow : Window
    {
        public AddDriverWindow()
        {
            InitializeComponent();
            DataContext = new AddDriverViewModel(new BusStationService(), PasswordBox);
        }
    }
}