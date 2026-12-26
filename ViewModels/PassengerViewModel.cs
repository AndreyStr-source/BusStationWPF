using BusStationWPF.Infrastructure;
using BusStationWPF.Models;
using BusStationWPF.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace BusStationWPF.ViewModels
{
    public class SeatModel : ViewModelBase
    {
        public int Number { get; set; }

        private bool _isSold;
        public bool IsSold
        {
            get => _isSold;
            set { _isSold = value; OnPropertyChanged(); OnPropertyChanged(nameof(Color)); }
        }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); OnPropertyChanged(nameof(Color)); }
        }

        public Brush Color
        {
            get
            {
                if (IsSold) return Brushes.LightCoral;
                if (IsSelected) return Brushes.Orange;
                return Brushes.LightGray;
            }
        }
    }

    public class PassengerViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly int _passengerId;

        public ObservableCollection<Trip> Trips { get; set; }
        public ObservableCollection<SeatModel> Seats { get; set; }
        public ObservableCollection<RouteStop> AvailableStops { get; set; }
        public ObservableCollection<Ticket> MyTickets { get; set; }

        private Trip? _selectedTrip;
        public Trip? SelectedTrip
        {
            get => _selectedTrip;
            set { _selectedTrip = value; OnPropertyChanged(); LoadSeats(); }
        }

        private Ticket? _selectedMyTicket;
        public Ticket? SelectedMyTicket
        {
            get => _selectedMyTicket;
            set { _selectedMyTicket = value; OnPropertyChanged(); }
        }

        private RouteStop? _selectedFromStop;
        public RouteStop? SelectedFromStop
        {
            get => _selectedFromStop;
            set { _selectedFromStop = value; OnPropertyChanged(); CalculatePrice(); }
        }

        private RouteStop? _selectedToStop;
        public RouteStop? SelectedToStop
        {
            get => _selectedToStop;
            set { _selectedToStop = value; OnPropertyChanged(); CalculatePrice(); }
        }

        private decimal _calculatedPrice;
        public decimal CalculatedPrice
        {
            get => _calculatedPrice;
            set { _calculatedPrice = value; OnPropertyChanged(); }
        }

        private string _selectedDiscountType = "NONE";
        public string SelectedDiscountType
        {
            get => _selectedDiscountType;
            set { _selectedDiscountType = value; OnPropertyChanged(); CalculatePrice(); }
        }

        private int _baggageCount;
        public int BaggageCount
        {
            get => _baggageCount;
            set { _baggageCount = value; OnPropertyChanged(); CalculatePrice(); }
        }

        public List<string> DiscountTypes { get; } = new List<string> { "NONE", "CHILD", "STUDENT", "PENSIONER" };
        private const decimal BaggageFeePerPlace = 200m;

        private DateTime? _selectedDate = DateTime.Today;
        public DateTime? SelectedDate
        {
            get => _selectedDate;
            set { _selectedDate = value; OnPropertyChanged(); SelectedTrip = null; FilterTrips(); }
        }

        private DateTime? _ticketFilterDate = DateTime.Today;
        public DateTime? TicketFilterDate
        {
            get => _ticketFilterDate;
            set { _ticketFilterDate = value; OnPropertyChanged(); FilterMyTickets(); }
        }

        public ICommand SelectSeatCommand { get; }
        public ICommand BuyCommand { get; }
        public ICommand PrintMyTicketCommand { get; }
        public ICommand LogoutCommand { get; }

        public PassengerViewModel(IBusStationService service, int passengerId)
        {
            _service = service;
            _passengerId = passengerId;

            Trips = new ObservableCollection<Trip>();
            Seats = new ObservableCollection<SeatModel>();
            AvailableStops = new ObservableCollection<RouteStop>();
            MyTickets = new ObservableCollection<Ticket>();

            SelectSeatCommand = new RelayCommand(SelectSeat);
            BuyCommand = new RelayCommand(BuyTicket);
            PrintMyTicketCommand = new RelayCommand(PrintMyTicket);
            LogoutCommand = new RelayCommand(Logout);

            FilterTrips();
            LoadMyTickets();
        }

        private decimal GetDiscountCoefficient() => SelectedDiscountType switch
        {
            "CHILD" => 0.5m,
            "STUDENT" => 0.75m,
            "PENSIONER" => 0.7m,
            _ => 1m
        };

        private void FilterTrips()
        {
            var allTrips = _service.GetTrips();
            Trips.Clear();

            if (SelectedDate.HasValue)
            {
                foreach (var t in allTrips.Where(t => t.DepartureDate.Date == SelectedDate.Value.Date))
                    Trips.Add(t);
            }
            else
            {
                foreach (var t in allTrips)
                    Trips.Add(t);
            }
        }

        private void LoadSeats()
        {
            if (SelectedTrip == null) return;

            AvailableStops.Clear();
            var stops = _service.GetRouteStops(SelectedTrip.RouteId);
            foreach (var stop in stops) AvailableStops.Add(stop);

            SelectedFromStop = stops.FirstOrDefault();
            SelectedToStop = stops.LastOrDefault();

            Seats.Clear();
            var soldSeats = _service.GetSoldSeats(SelectedTrip.Id);

            for (int i = 1; i <= 20; i++)
            {
                Seats.Add(new SeatModel { Number = i, IsSold = soldSeats.Contains(i) });
            }
        }

        private void CalculatePrice()
        {
            if (SelectedTrip == null || SelectedFromStop == null || SelectedToStop == null)
            {
                CalculatedPrice = 0;
                return;
            }

            decimal distance = SelectedToStop.KilometersFromStart - SelectedFromStop.KilometersFromStart;
            if (distance <= 0)
                throw new ArgumentException("Конечная остановка должна быть дальше начальной!");

            decimal totalDistance = AvailableStops.LastOrDefault()?.KilometersFromStart ?? 1;
            if (totalDistance == 0) totalDistance = 1;

            decimal basePrice = (SelectedTrip.TicketPrice / totalDistance) * distance;
            decimal withDiscount = basePrice * GetDiscountCoefficient();
            CalculatedPrice = withDiscount + BaggageCount * BaggageFeePerPlace;
        }

        private void SelectSeat(object? obj)
        {
            if (obj is SeatModel seat && !seat.IsSold)
            {
                foreach (var s in Seats) s.IsSelected = false;
                seat.IsSelected = true;
            }
        }

        private void BuyTicket(object? obj)
        {
            var selectedSeat = Seats.FirstOrDefault(s => s.IsSelected);

            if (SelectedTrip == null || selectedSeat == null || SelectedFromStop == null || SelectedToStop == null)
            {
                MessageBox.Show("Выберите рейс, место и остановки!");
                return;
            }

            if (CalculatedPrice <= 0)
            {
                MessageBox.Show("Конечная остановка должна быть дальше начальной!");
                return;
            }

            try
            {
                _service.BuyTicket(
                    SelectedTrip.Id,
                    selectedSeat.Number,
                    _passengerId,
                    CalculatedPrice,
                    SelectedFromStop.Id,
                    SelectedToStop.Id,
                    SelectedDiscountType,
                    BaggageCount);

                MessageBox.Show($"Билет на место {selectedSeat.Number} куплен!\nСтоимость: {CalculatedPrice:N2} руб.");
                LoadSeats();
                LoadMyTickets();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при покупке: " + ex.Message);
            }
        }

        private void PrintMyTicket(object? obj)
        {
            if (SelectedMyTicket == null) { MessageBox.Show("Выберите билет"); return; }
            try
            {
                new TicketPrinter().Print(SelectedMyTicket);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка печати: " + ex.Message);
            }
        }

        public void LoadMyTickets()
        {
            FilterMyTickets();
        }

        private void FilterMyTickets()
        {
            MyTickets.Clear();
            var all = _service.GetTicketsByPassenger(_passengerId);

            if (TicketFilterDate.HasValue)
                all = all.Where(t => t.SaleDate.Date == TicketFilterDate.Value.Date).ToList();

            foreach (var ticket in all)
                MyTickets.Add(ticket);
        }

        private void Logout(object? parameter)
        {
            new LoginWindow().Show();
            Application.Current.Windows.OfType<PassengerWindow>().FirstOrDefault()?.Close();
        }
    }
}