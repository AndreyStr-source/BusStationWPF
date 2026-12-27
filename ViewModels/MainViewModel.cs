using BusStationWPF.Infrastructure;
using BusStationWPF.Models;
using BusStationWPF.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly string _login;
        private readonly string _role;

        public bool IsAdmin => _role == "ADMIN";
        public bool CanEditReferences => _role == "ADMIN";
        public bool IsReferencesReadOnly => !CanEditReferences;
        public string WelcomeText => $"Пользователь: {_login} ({_role})";

        public ObservableCollection<Trip> Trips { get; set; }
        public ObservableCollection<Bus> Buses { get; set; }
        public ObservableCollection<Route> Routes { get; set; }
        public ObservableCollection<Driver> Drivers { get; set; }
        public ObservableCollection<Ticket> SoldTickets { get; set; }
        public ObservableCollection<RouteStop> AvailableStops { get; set; }
        public ObservableCollection<Trip> SearchResults { get; set; }
        public ObservableCollection<User> Users { get; set; }
        public ObservableCollection<AuditLog> AuditLogs { get; set; }

        private Trip? _selectedTrip;
        public Trip? SelectedTrip
        {
            get => _selectedTrip;
            set { _selectedTrip = value; OnPropertyChanged(); LoadStops(); }
        }

        private Ticket? _selectedTicket;
        public Ticket? SelectedTicket
        {
            get => _selectedTicket;
            set { _selectedTicket = value; OnPropertyChanged(); }
        }

        private User? _selectedUser;
        public User? SelectedUser
        {
            get => _selectedUser;
            set { _selectedUser = value; OnPropertyChanged(); }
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

        private string _passengerName = string.Empty;
        public string PassengerName
        {
            get => _passengerName;
            set { _passengerName = value; OnPropertyChanged(); }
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

        private string _searchQuery = string.Empty;
        public string SearchQuery
        {
            get => _searchQuery;
            set { _searchQuery = value; OnPropertyChanged(); }
        }

        private DateTime? _searchDate = DateTime.Today;
        public DateTime? SearchDate
        {
            get => _searchDate;
            set { _searchDate = value; OnPropertyChanged(); }
        }

        private DateTime _reportFrom = DateTime.UtcNow.Date;
        public DateTime ReportFrom
        {
            get => _reportFrom;
            set { _reportFrom = value; OnPropertyChanged(); }
        }

        private DateTime _reportTo = DateTime.UtcNow.Date;
        public DateTime ReportTo
        {
            get => _reportTo;
            set { _reportTo = value; OnPropertyChanged(); }
        }

        private string _reportText = string.Empty;
        public string ReportText
        {
            get => _reportText;
            set { _reportText = value; OnPropertyChanged(); }
        }

        public ICommand SellTicketCommand { get; }
        public ICommand ReportCommand { get; }
        public ICommand SaveChangesCommand { get; }
        public ICommand ReturnTicketCommand { get; }
        public ICommand PrintTicketCommand { get; }
        public ICommand SendTripCommand { get; }
        public ICommand CancelTripCommand { get; }
        public ICommand SearchTripsCommand { get; }
        public ICommand ReportPeriodCommand { get; }
        public ICommand ExportCsvCommand { get; }
        public ICommand BlockUserCommand { get; }
        public ICommand UnblockUserCommand { get; }
        public ICommand LoadAuditCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand AddDriverCommand { get; }
        public ICommand AddRouteCommand { get; }
        public ICommand EditRouteCommand { get; }
        public ICommand DeleteRouteCommand { get; }
        public ICommand DeleteBusCommand { get; }
        public ICommand AddTripCommand { get; }
        public ICommand EditTripCommand { get; }

        public MainViewModel(IBusStationService service) : this(service, "admin", "ADMIN") { }

        public MainViewModel(IBusStationService service, string login, string role)
        {
            _service = service;
            _login = login;
            _role = role;

            Trips = new ObservableCollection<Trip>();
            Buses = new ObservableCollection<Bus>();
            Routes = new ObservableCollection<Route>();
            Drivers = new ObservableCollection<Driver>();
            SoldTickets = new ObservableCollection<Ticket>();
            AvailableStops = new ObservableCollection<RouteStop>();
            SearchResults = new ObservableCollection<Trip>();
            Users = new ObservableCollection<User>();
            AuditLogs = new ObservableCollection<AuditLog>();

            SellTicketCommand = new RelayCommand(SellTicket);
            ReportCommand = new RelayCommand(GenerateReport);
            SaveChangesCommand = new RelayCommand(SaveChanges);
            ReturnTicketCommand = new RelayCommand(ReturnTicket);
            PrintTicketCommand = new RelayCommand(PrintTicket);
            SendTripCommand = new RelayCommand(p => ChangeStatus(p as string));
            CancelTripCommand = new RelayCommand(CancelSelectedTrip);
            SearchTripsCommand = new RelayCommand(SearchTrips);
            ReportPeriodCommand = new RelayCommand(GeneratePeriodReport);
            ExportCsvCommand = new RelayCommand(ExportCsv);
            BlockUserCommand = new RelayCommand(BlockUser);
            UnblockUserCommand = new RelayCommand(UnblockUser);
            LoadAuditCommand = new RelayCommand(LoadAudit);
            LogoutCommand = new RelayCommand(Logout);
            AddDriverCommand = new RelayCommand(AddDriver);
            AddRouteCommand = new RelayCommand(AddRoute);
            EditRouteCommand = new RelayCommand(EditRoute);
            DeleteRouteCommand = new RelayCommand(DeleteRoute);
            DeleteBusCommand = new RelayCommand(DeleteBus);
            AddTripCommand = new RelayCommand(AddTrip);
            EditTripCommand = new RelayCommand(EditTrip);

            LoadData();
        }

        private void LoadData()
        {
            Trips.Clear();
            foreach (var trip in _service.GetTrips()) Trips.Add(trip);

            Buses.Clear();
            foreach (var bus in _service.GetBuses()) Buses.Add(bus);

            Routes.Clear();
            foreach (var route in _service.GetRoutes()) Routes.Add(route);

            Drivers.Clear();
            foreach (var driver in _service.GetDrivers()) Drivers.Add(driver);

            SoldTickets.Clear();
            foreach (var t in _service.GetTickets()) SoldTickets.Add(t);

            Users.Clear();
            foreach (var u in _service.GetUsers()) Users.Add(u);
        }

        private void LoadStops()
        {
            if (SelectedTrip == null) return;

            AvailableStops.Clear();
            var stops = _service.GetRouteStops(SelectedTrip.RouteId);
            foreach (var stop in stops) AvailableStops.Add(stop);

            SelectedFromStop = stops.FirstOrDefault();
            SelectedToStop = stops.LastOrDefault();
        }

        private decimal GetDiscountCoefficient() => SelectedDiscountType switch
        {
            "CHILD" => 0.5m,
            "STUDENT" => 0.75m,
            "PENSIONER" => 0.7m,
            _ => 1m
        };

        private void CalculatePrice()
        {
            if (SelectedTrip == null || SelectedFromStop == null || SelectedToStop == null)
            {
                CalculatedPrice = 0;
                return;
            }

            decimal distance = SelectedToStop.KilometersFromStart - SelectedFromStop.KilometersFromStart;
            if (distance <= 0) { CalculatedPrice = 0; return; }

            decimal totalDistance = AvailableStops.LastOrDefault()?.KilometersFromStart ?? 1;
            if (totalDistance == 0) totalDistance = 1;

            decimal basePrice = (SelectedTrip.TicketPrice / totalDistance) * distance;
            decimal withDiscount = basePrice * GetDiscountCoefficient();
            CalculatedPrice = withDiscount + BaggageCount * BaggageFeePerPlace;
        }

        private void SaveChanges(object? parameter)
        {
            try
            {
                _service.SaveChanges(Buses.ToList(), Routes.ToList(), Drivers.ToList(), Trips.ToList());
                MessageBox.Show("Данные сохранены");
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void SellTicket(object? parameter)
        {
            if (SelectedTrip == null) { MessageBox.Show("Выберите рейс"); return; }
            if (string.IsNullOrWhiteSpace(PassengerName)) { MessageBox.Show("Введите ФИО"); return; }
            if (SelectedFromStop == null || SelectedToStop == null || CalculatedPrice <= 0)
            {
                MessageBox.Show("Выберите корректные остановки");
                return;
            }

            try
            {
                string passengerFio = _service.SellTicket(
                    SelectedTrip.Id,
                    PassengerName,
                    CalculatedPrice,
                    SelectedFromStop.Id,
                    SelectedToStop.Id,
                    SelectedDiscountType,
                    BaggageCount);

                MessageBox.Show($"Билет продан на имя {passengerFio}\nК оплате: {CalculatedPrice:N2} руб.");
                PassengerName = string.Empty;
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка продажи: " + ex.Message);
            }
        }

        private void ReturnTicket(object? parameter)
        {
            if (SelectedTicket == null) { MessageBox.Show("Выберите билет в таблице"); return; }

            var confirm = MessageBox.Show(
                $"Вернуть билет {SelectedTicket.TicketNumber}?\nМесто будет освобождено.",
                "Подтверждение возврата",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                _service.ReturnTicket(SelectedTicket.Id);
                MessageBox.Show("Билет возвращён");
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void PrintTicket(object? parameter)
        {
            if (SelectedTicket == null) { MessageBox.Show("Выберите билет"); return; }
            try
            {
                new TicketPrinter().Print(SelectedTicket);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка печати: " + ex.Message);
            }
        }

        private void ChangeStatus(string? status)
        {
            if (SelectedTrip == null) { MessageBox.Show("Выберите рейс"); return; }
            if (string.IsNullOrWhiteSpace(status)) return;

            if (status == "IN_TRANSIT" || status == "ARRIVED")
            {
                var confirm = MessageBox.Show(
                    $"Перевести рейс {SelectedTrip.TripNumber} в статус «{status}»?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes) return;
            }

            try
            {
                _service.ChangeTripStatus(SelectedTrip.Id, status);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void CancelSelectedTrip(object? parameter)
        {
            if (SelectedTrip == null) { MessageBox.Show("Выберите рейс"); return; }
            var r = MessageBox.Show($"Отменить рейс {SelectedTrip.TripNumber}? Все билеты будут возвращены.", "Подтверждение", MessageBoxButton.YesNo);
            if (r != MessageBoxResult.Yes) return;

            try
            {
                _service.CancelTrip(SelectedTrip.Id);
                MessageBox.Show("Рейс отменён, билеты возвращены");
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void SearchTrips(object? parameter)
        {
            SearchResults.Clear();
            foreach (var t in _service.SearchTrips(SearchQuery, SearchDate))
                SearchResults.Add(t);
        }

        private void GenerateReport(object? parameter)
        {
            string report = _service.GenerateReport();
            ReportText = report;
            MessageBox.Show(report);
        }

        private void GeneratePeriodReport(object? parameter)
        {
            string report = _service.GenerateReportForPeriod(ReportFrom, ReportTo);
            ReportText = report;
        }

        private void ExportCsv(object? parameter)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = $"report_{ReportFrom:yyyyMMdd}_{ReportTo:yyyyMMdd}.csv"
            };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _service.ExportReportToCsv(ReportFrom, ReportTo, dialog.FileName);
                    MessageBox.Show("Отчёт выгружен: " + dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка экспорта: " + ex.Message);
                }
            }
        }

        private void BlockUser(object? parameter)
        {
            if (SelectedUser == null) { MessageBox.Show("Выберите пользователя"); return; }

            var confirm = MessageBox.Show(
                $"Заблокировать пользователя «{SelectedUser.Login}»?\nОн не сможет войти в систему.",
                "Подтверждение блокировки",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            _service.SetUserBlocked(SelectedUser.Id, true);
            SelectedUser.IsBlocked = true;
            OnPropertyChanged(nameof(SelectedUser));
        }

        private void UnblockUser(object? parameter)
        {
            if (SelectedUser == null) { MessageBox.Show("Выберите пользователя"); return; }
            _service.SetUserBlocked(SelectedUser.Id, false);
            SelectedUser.IsBlocked = false;
            OnPropertyChanged(nameof(SelectedUser));
        }

        private void LoadAudit(object? parameter)
        {
            AuditLogs.Clear();
            foreach (var log in _service.GetAuditLogs()) AuditLogs.Add(log);
        }

        private void Logout(object? parameter)
        {
            new LoginWindow().Show();
            Application.Current.Windows.OfType<MainWindow>().FirstOrDefault()?.Close();
        }

        private void AddDriver(object? parameter)
        {
            var window = new AddDriverWindow();
            if (window.ShowDialog() == true)
            {
                LoadData();
                MessageBox.Show("Водитель добавлен");
            }
        }

        private void AddRoute(object? parameter)
        {
            var window = new RouteEditorWindow();
            if (window.ShowDialog() == true)
            {
                LoadData();
                MessageBox.Show("Маршрут сохранён");
            }
        }

        private void EditRoute(object? parameter)
        {
            if (SelectedRoute == null) { MessageBox.Show("Выберите маршрут"); return; }

            var window = new RouteEditorWindow(SelectedRoute);
            if (window.ShowDialog() == true)
            {
                LoadData();
                MessageBox.Show("Маршрут сохранён");
            }
        }

        private void DeleteRoute(object? parameter)
        {
            if (SelectedRoute == null) { MessageBox.Show("Выберите маршрут"); return; }

            var r = MessageBox.Show($"Удалить маршрут {SelectedRoute.RouteCode}?", "Подтверждение", MessageBoxButton.YesNo);
            if (r != MessageBoxResult.Yes) return;

            try
            {
                _service.DeleteRoute(SelectedRoute.Id);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void DeleteBus(object? parameter)
        {
            if (SelectedBus == null) { MessageBox.Show("Выберите автобус"); return; }

            var r = MessageBox.Show($"Удалить автобус {SelectedBus.PlateNumber}?", "Подтверждение", MessageBoxButton.YesNo);
            if (r != MessageBoxResult.Yes) return;

            try
            {
                _service.DeleteBus(SelectedBus.Id);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void AddTrip(object? parameter)
        {
            var window = new TripEditorWindow();
            if (window.ShowDialog() == true)
            {
                LoadData();
                MessageBox.Show("Рейс создан");
            }
        }

        private void EditTrip(object? parameter)
        {
            if (SelectedTrip == null) { MessageBox.Show("Выберите рейс"); return; }

            var window = new TripEditorWindow(SelectedTrip);
            if (window.ShowDialog() == true)
            {
                LoadData();
                MessageBox.Show("Рейс сохранён");
            }
        }

    }
}