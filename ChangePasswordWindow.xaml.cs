using System.Windows;
using System.Windows.Controls;
using BusStationWPF.Services;
using BusStationWPF.ViewModels;

namespace BusStationWPF
{
    public partial class ChangePasswordWindow : Window
    {
        public ChangePasswordWindow()
        {
            InitializeComponent();
            DataContext = new ChangePasswordViewModel(new BusStationService(), OldPassBox, NewPassBox);
        }
    }
}