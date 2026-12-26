using System.Windows;
using BusStationWPF.Models;
using BusStationWPF.Services;
using BusStationWPF.ViewModels;

namespace BusStationWPF
{
    public partial class RouteEditorWindow : Window
    {
        public RouteEditorWindow(Route? route = null)
        {
            InitializeComponent();
            DataContext = new RouteEditorViewModel(new BusStationService(), route);
        }
    }
}