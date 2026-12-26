using BusStationWPF.Infrastructure;
using BusStationWPF.Models;
using BusStationWPF.Services;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class RouteStopRow : ViewModelBase
    {
        private Stop? _selectedStop;
        public Stop? SelectedStop
        {
            get => _selectedStop;
            set { _selectedStop = value; OnPropertyChanged(); }
        }

        private decimal _km;
        public decimal Km
        {
            get => _km;
            set { _km = value; OnPropertyChanged(); }
        }

        private string _arrivalTime = string.Empty;
        public string ArrivalTime
        {
            get => _arrivalTime;
            set { _arrivalTime = value; OnPropertyChanged(); }
        }
    }

    public class RouteEditorViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly int _routeId;

        public string Header => _routeId == 0 ? "Новый маршрут" : "Редактирование маршрута";

        public ObservableCollection<Stop> AvailableStops { get; set; }
        public ObservableCollection<RouteStopRow> Stops { get; set; }

        private string _routeCode = string.Empty;
        public string RouteCode
        {
            get => _routeCode;
            set { _routeCode = value; OnPropertyChanged(); }
        }

        private string _departurePoint = string.Empty;
        public string DeparturePoint
        {
            get => _departurePoint;
            set { _departurePoint = value; OnPropertyChanged(); }
        }

        private string _destinationPoint = string.Empty;
        public string DestinationPoint
        {
            get => _destinationPoint;
            set { _destinationPoint = value; OnPropertyChanged(); }
        }

        private decimal _distance;
        public decimal Distance
        {
            get => _distance;
            set { _distance = value; OnPropertyChanged(); }
        }

        public bool Saved { get; private set; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand AddRowCommand { get; }
        public ICommand RemoveRowCommand { get; }
        public ICommand AddStopCommand { get; }

        public RouteEditorViewModel(IBusStationService service, Route? route)
        {
            _service = service;
            _routeId = route?.Id ?? 0;

            AvailableStops = new ObservableCollection<Stop>(_service.GetStops());
            Stops = new ObservableCollection<RouteStopRow>();

            SaveCommand = new RelayCommand(DoSave);
            CancelCommand = new RelayCommand(DoCancel);
            AddRowCommand = new RelayCommand(AddRow);
            RemoveRowCommand = new RelayCommand(RemoveRow);
            AddStopCommand = new RelayCommand(AddStop);

            if (route != null)
            {
                RouteCode = route.RouteCode;
                DeparturePoint = route.DeparturePoint;
                DestinationPoint = route.DestinationPoint;
                Distance = route.Distance;

                var existingStops = _service.GetRouteStops(route.Id);
                foreach (var rs in existingStops)
                {
                    Stops.Add(new RouteStopRow
                    {
                        SelectedStop = AvailableStops.FirstOrDefault(s => s.Id == rs.StopId),
                        Km = rs.KilometersFromStart,
                        ArrivalTime = rs.ArrivalTime.HasValue ? rs.ArrivalTime.Value.ToString(@"hh\:mm") : ""
                    });
                }
            }
        }

        private void AddRow(object? obj)
        {
            Stops.Add(new RouteStopRow());
        }

        private void RemoveRow(object? obj)
        {
            if (obj is RouteStopRow row)
                Stops.Remove(row);
        }

        private void AddStop(object? obj)
        {
            var w = new AddStopWindow();
            if (w.ShowDialog() == true && w.CreatedStop != null)
            {
                AvailableStops.Add(w.CreatedStop);
                Stops.Add(new RouteStopRow { SelectedStop = w.CreatedStop });
            }
        }

        private void DoSave(object? obj)
        {
            try
            {
                var route = new Route
                {
                    Id = _routeId,
                    RouteCode = RouteCode,
                    DeparturePoint = DeparturePoint,
                    DestinationPoint = DestinationPoint,
                    Distance = Distance
                };

                var rows = Stops.Where(r => r.SelectedStop != null).ToList();

                if (rows.Count != Stops.Count)
                {
                    MessageBox.Show("В одной из строк не выбрана остановка");
                    return;
                }

                var routeStops = Stops.Select(r =>
                {
                    TimeSpan? arr = null;
                    if (!string.IsNullOrWhiteSpace(r.ArrivalTime) &&
                        TimeSpan.TryParseExact(r.ArrivalTime.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var t))
                        arr = t;

                    return new RouteStop
                    {
                        StopId = r.SelectedStop!.Id,
                        KilometersFromStart = r.Km,
                        ArrivalTime = arr
                    };
                }).ToList();

                _service.SaveRoute(route, routeStops);
                Saved = true;
                CloseWindow(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void DoCancel(object? obj)
        {
            CloseWindow(false);
        }

        private void CloseWindow(bool result)
        {
            foreach (Window w in Application.Current.Windows)
            {
                if (w is RouteEditorWindow)
                {
                    w.DialogResult = result;
                    return;
                }
            }
        }
    }
}