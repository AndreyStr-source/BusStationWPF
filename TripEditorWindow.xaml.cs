using System.Windows;
using BusStationWPF.Models;
using BusStationWPF.Services;
using BusStationWPF.ViewModels;

namespace BusStationWPF
{
    public partial class TripEditorWindow : Window
    {
        public TripEditorWindow(Trip? trip = null)
        {
            InitializeComponent();
            DataContext = new TripEditorViewModel(new BusStationService(), trip);
        }
    }
}