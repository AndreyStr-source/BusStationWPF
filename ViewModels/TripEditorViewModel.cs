using BusStationWPF.Infrastructure;
using BusStationWPF.Models;
using BusStationWPF.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class TripEditorViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly int _tripId;

        public string Header => _tripId == 0 ? "Новый рейс" : "Редактирование рейса";

        public ObservableCollection<Route> AvailableRoutes { get; set; }
        public ObservableCollection<Bus> AvailableBuses { get; set; }
        public ObservableCollection<Driver> AvailableDrivers { get; set; }

        private string _tripNumber = string.Empty;
        public string TripNumber
        {
            get => _tripNumber;
            set { _tripNumber = value; OnPropertyChanged(); }
        }

        private DateTime _departureDate = DateTime.Today;
        public DateTime DepartureDate
        {
            get => _departureDate;
            set { _departureDate = value; OnPropertyChanged(); }
        }

        private string _departureTime = "08:00";
        public string DepartureTime
        {
            get => _departureTime;
            set { _departureTime = value; OnPropertyChanged(); }
        }

        private string _arrivalTime = "12:00";
        public string ArrivalTime
        {
            get => _arrivalTime;
            set { _arrivalTime = value; OnPropertyChanged(); }
        }

        private decimal _ticketPrice;
        public decimal TicketPrice
        {
            get => _ticketPrice;
            set { _ticketPrice = value; OnPropertyChanged(); }
        }

        private Route? _selectedRoute;
        public Route? SelectedRoute
        {
            get => _selectedRoute;
            set { _selectedRoute = value; OnPropertyChanged(); }
        }

        private Bus? _selectedBus;
        public Bus? SelectedBus
        {
            get => _selectedBus;
            set { _selectedBus = value; OnPropertyChanged(); }
        }

        private Driver? _selectedDriver;
        public Driver? SelectedDriver
        {
            get => _selectedDriver;
            set { _selectedDriver = value; OnPropertyChanged(); }
        }

        private bool _createSeries;
        public bool CreateSeries
        {
            get => _createSeries;
            set { _createSeries = value; OnPropertyChanged(); }
        }

        private int _seriesDays = 5;
        public int SeriesDays
        {
            get => _seriesDays;
            set { _seriesDays = value; OnPropertyChanged(); }
        }

        private string _seriesMode = "DAILY";
        public string SeriesMode
        {
            get => _seriesMode;
            set { _seriesMode = value; OnPropertyChanged(); }
        }

        public List<string> SeriesModes { get; } = new List<string> { "DAILY", "WEEKDAYS", "WEEKENDS" };

        public bool Saved { get; private set; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public TripEditorViewModel(IBusStationService service, Trip? trip)
        {
            _service = service;
            _tripId = trip?.Id ?? 0;

            AvailableRoutes = new ObservableCollection<Route>(_service.GetRoutes());
            AvailableBuses = new ObservableCollection<Bus>(_service.GetBuses());
            AvailableDrivers = new ObservableCollection<Driver>(_service.GetDrivers());

            SaveCommand = new RelayCommand(DoSave);
            CancelCommand = new RelayCommand(DoCancel);

            if (trip != null)
            {
                TripNumber = trip.TripNumber;
                DepartureDate = trip.DepartureDate;
                DepartureTime = trip.DepartureTime.ToString(@"hh\:mm");
                ArrivalTime = trip.ArrivalTime.ToString(@"hh\:mm");
                TicketPrice = trip.TicketPrice;

                SelectedRoute = AvailableRoutes.FirstOrDefault(r => r.Id == trip.RouteId);
                SelectedBus = AvailableBuses.FirstOrDefault(b => b.Id == trip.BusId);
                SelectedDriver = AvailableDrivers.FirstOrDefault(d => d.UserId == trip.DriverId);
            }
        }

        private void DoSave(object? obj)
        {
            try
            {
                if (SelectedRoute == null || SelectedBus == null || SelectedDriver == null)
                {
                    MessageBox.Show("Выберите маршрут, автобус и водителя");
                    return;
                }

                if (!TimeSpan.TryParseExact(DepartureTime.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var dep))
                {
                    MessageBox.Show("Время отправления в формате чч:мм (например, 08:30)");
                    return;
                }

                if (!TimeSpan.TryParseExact(ArrivalTime.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var arr))
                {
                    MessageBox.Show("Время прибытия в формате чч:мм (например, 12:30)");
                    return;
                }

                var trip = new Trip
                {
                    Id = _tripId,
                    TripNumber = TripNumber.Trim(),
                    DepartureDate = DepartureDate,
                    DepartureTime = dep,
                    ArrivalTime = arr,
                    TicketPrice = TicketPrice,
                    RouteId = SelectedRoute.Id,
                    BusId = SelectedBus.Id,
                    DriverId = SelectedDriver.UserId,
                    TripStatus = "PLANNED"
                };

                _service.SaveTrip(trip);
                int createdCount = 1;

                if (CreateSeries && SeriesDays > 0 && _tripId == 0)
                {
                    for (int i = 1; i < SeriesDays; i++)
                    {
                        var date = trip.DepartureDate.AddDays(i);

                        if (SeriesMode == "WEEKDAYS" && (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday))
                            continue;
                        if (SeriesMode == "WEEKENDS" && date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                            continue;

                        var copy = new Trip
                        {
                            TripNumber = trip.TripNumber + "-" + date.ToString("ddMM"),
                            DepartureDate = date,
                            DepartureTime = trip.DepartureTime,
                            ArrivalTime = trip.ArrivalTime,
                            TicketPrice = trip.TicketPrice,
                            RouteId = trip.RouteId,
                            BusId = trip.BusId,
                            DriverId = trip.DriverId,
                            TripStatus = "PLANNED"
                        };

                        try
                        {
                            _service.SaveTrip(copy);
                            createdCount++;
                        }
                        catch
                        {
                            // пропускаем дни с конфликтами
                        }
                    }
                }

                if (CreateSeries && _tripId == 0 && SeriesDays > 0)
                    MessageBox.Show($"Создано рейсов: {createdCount}");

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
                if (w is TripEditorWindow)
                {
                    w.DialogResult = result;
                    return;
                }
            }
        }
    }
}