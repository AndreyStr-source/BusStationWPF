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
using System.Windows.Threading;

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
        private readonly DispatcherTimer _bookingTimer;

        public ObservableCollection<Trip> Trips { get; set; }
        public ObservableCollection<SeatModel> Seats { get; set; }
        public ObservableCollection<RouteStop> AvailableStops { get; set; }
        public ObservableCollection<Ticket> MyTickets { get; set; }

        // для фильтра рейсов
        public ObservableCollection<string> DeparturePoints { get; set; }
        public ObservableCollection<string> DestinationPoints { get; set; }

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
            set
            {
                _selectedFromStop = value;
                OnPropertyChanged();
                UpdateSeatAvailability();
                CalculatePrice();
            }
        }

        private RouteStop? _selectedToStop;
        public RouteStop? SelectedToStop
        {
            get => _selectedToStop;
            set
            {
                _selectedToStop = value;
                OnPropertyChanged();
                UpdateSeatAvailability();
                CalculatePrice();
            }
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
            set { _selectedDate = value; OnPropertyChanged(); }
        }

        private string? _filterFrom;
        public string? FilterFrom
        {
            get => _filterFrom;
            set { _filterFrom = value; OnPropertyChanged(); }
        }

        private string? _filterTo;
        public string? FilterTo
        {
            get => _filterTo;
            set { _filterTo = value; OnPropertyChanged(); }
        }

        private DateTime? _ticketFilterDate = DateTime.Today;
        public DateTime? TicketFilterDate
        {
            get => _ticketFilterDate;
            set { _ticketFilterDate = value; OnPropertyChanged(); FilterMyTickets(); }
        }

        public bool HasNoTrips => Trips.Count == 0;

        public ICommand SelectSeatCommand { get; }
        public ICommand BuyCommand { get; }
        public ICommand PrintMyTicketCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand SearchTripsCommand { get; }
        public ICommand ResetFiltersCommand { get; }
        public ICommand BookCommand { get; }
        public ICommand PayMyTicketCommand { get; }
        public PassengerViewModel(IBusStationService service, int passengerId)
        {
            _service = service;
            _passengerId = passengerId;

            Trips = new ObservableCollection<Trip>();
            Seats = new ObservableCollection<SeatModel>();
            AvailableStops = new ObservableCollection<RouteStop>();
            MyTickets = new ObservableCollection<Ticket>();
            DeparturePoints = new ObservableCollection<string>();
            DestinationPoints = new ObservableCollection<string>();

            SelectSeatCommand = new RelayCommand(SelectSeat);
            BuyCommand = new RelayCommand(BuyTicket);
            PrintMyTicketCommand = new RelayCommand(PrintMyTicket);
            LogoutCommand = new RelayCommand(Logout);
            SearchTripsCommand = new RelayCommand(_ => FilterTrips());
            ResetFiltersCommand = new RelayCommand(_ => ResetFilters());
            BookCommand = new RelayCommand(BookTicket);
            PayMyTicketCommand = new RelayCommand(PayMyTicket);

            LoadFilterPoints();
            FilterTrips();
            LoadMyTickets();
            _bookingTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(1)
            };
            _bookingTimer.Tick += (s, e) => RefreshAfterExpire();
            _bookingTimer.Start();
        }
        private void LoadFilterPoints()
        {
            var routes = _service.GetRoutes();
            DeparturePoints.Clear();
            DestinationPoints.Clear();

            foreach (var p in routes.Select(r => r.DeparturePoint).Distinct().OrderBy(p => p))
                DeparturePoints.Add(p);

            foreach (var p in routes.Select(r => r.DestinationPoint).Distinct().OrderBy(p => p))
                DestinationPoints.Add(p);
        }

        private void ResetFilters()
        {
            SelectedDate = null;
            FilterFrom = null;
            FilterTo = null;
            FilterTrips();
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
            SelectedTrip = null;
            var allTrips = _service.GetTrips();
            IEnumerable<Trip> filtered = allTrips;

            if (SelectedDate.HasValue)
                filtered = filtered.Where(t => t.DepartureDate.Date == SelectedDate.Value.Date);

            if (!string.IsNullOrWhiteSpace(FilterFrom))
                filtered = filtered.Where(t => t.Route != null && t.Route.DeparturePoint == FilterFrom);

            if (!string.IsNullOrWhiteSpace(FilterTo))
                filtered = filtered.Where(t => t.Route != null && t.Route.DestinationPoint == FilterTo);

            Trips.Clear();
            foreach (var t in filtered.OrderBy(t => t.DepartureTime))
                Trips.Add(t);

            OnPropertyChanged(nameof(HasNoTrips));
        }

        private void LoadSeats()
        {
            if (SelectedTrip == null)
            {
                AvailableStops.Clear();
                Seats.Clear();
                SelectedFromStop = null;
                SelectedToStop = null;
                CalculatedPrice = 0;
                return;
            }

            AvailableStops.Clear();
            var stops = _service.GetRouteStops(SelectedTrip.RouteId);
            foreach (var stop in stops) AvailableStops.Add(stop);

            SelectedFromStop = stops.FirstOrDefault();
            SelectedToStop = stops.LastOrDefault();

            Seats.Clear();
            for (int i = 1; i <= 20; i++)
                Seats.Add(new SeatModel { Number = i, IsSold = false });

            UpdateSeatAvailability();
        }
        private void UpdateSeatAvailability()
        {
            if (SelectedTrip == null || SelectedFromStop == null || SelectedToStop == null)
            {
                foreach (var seat in Seats)
                {
                    seat.IsSold = false;
                    seat.IsSelected = false;
                }
                return;
            }

            decimal fromKm = SelectedFromStop.KilometersFromStart;
            decimal toKm = SelectedToStop.KilometersFromStart;

            if (fromKm >= toKm)
            {
                foreach (var seat in Seats)
                {
                    seat.IsSold = false;
                    seat.IsSelected = false;
                }
                return;
            }

            var occupied = _service.GetOccupiedSeatsOnSegment(SelectedTrip.Id, fromKm, toKm);

            foreach (var seat in Seats)
            {
                seat.IsSold = occupied.Contains(seat.Number);
                if (seat.IsSold) seat.IsSelected = false;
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
            {
                CalculatedPrice = 0;
                return;
            }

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
            var confirm = MessageBox.Show($"Купить билет на место {selectedSeat.Number}?\nСумма: {CalculatedPrice:N2} руб.","Подтверждение покупки",MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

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
    private void BookTicket(object? obj)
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

            var confirm = MessageBox.Show(
        $"Забронировать место {selectedSeat.Number} на 30 минут?\nСумма: {CalculatedPrice:N2} руб.",
        "Подтверждение бронирования",
        MessageBoxButton.YesNo,
        MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
        {
            _service.BookTicket(
                SelectedTrip.Id,
                selectedSeat.Number,
                _passengerId,
                CalculatedPrice,
                SelectedFromStop.Id,
                SelectedToStop.Id,
                SelectedDiscountType,
                BaggageCount);

            MessageBox.Show($"Место {selectedSeat.Number} забронировано на 30 минут.\nОплатите бронь в разделе «Мои билеты».");
            LoadSeats();
            LoadMyTickets();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка при бронировании: " + ex.Message);
        }

    }
    private void PayMyTicket(object? obj)
    {
        if (SelectedMyTicket == null)
        {
            MessageBox.Show("Выберите бронь в таблице");
            return;
        }

        if (SelectedMyTicket.TicketStatus != "BOOKED")
        {
            MessageBox.Show("Оплатить можно только бронь со статусом BOOKED");
            return;
        }

            var confirm = MessageBox.Show(
        $"Оплатить бронь {SelectedMyTicket.TicketNumber}?\nСумма: {SelectedMyTicket.FinalPrice:N2} руб.",
        "Подтверждение оплаты",
        MessageBoxButton.YesNo,
        MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
        {
            _service.PayTicket(SelectedMyTicket.Id, "CARD");
            MessageBox.Show($"Билет {SelectedMyTicket.TicketNumber} оплачен.");
            LoadSeats();
            LoadMyTickets();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка при оплате: " + ex.Message);
        }
    }
    private void RefreshAfterExpire()
    {
        try
        {
            _service.ExpireBookings();
            FilterMyTickets();

            if (SelectedTrip != null)
            {
                var selectedNumber = Seats.FirstOrDefault(s => s.IsSelected)?.Number;
                LoadSeats();

                if (selectedNumber.HasValue)
                {
                    var seat = Seats.FirstOrDefault(s => s.Number == selectedNumber.Value && !s.IsSold);
                    if (seat != null) seat.IsSelected = true;
                }
            }
        }
        catch
        {
            
        }
    }
}
}