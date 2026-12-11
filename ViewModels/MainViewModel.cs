using BusStationWPF.Data;
using BusStationWPF.Infrastructure;
using BusStationWPF.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        public ObservableCollection<Trip> Trips { get; set; }
        public ObservableCollection<Bus> Buses { get; set; }
        public ObservableCollection<Route> Routes { get; set; }
        public ObservableCollection<Driver> Drivers { get; set; }
        public ObservableCollection<Ticket> SoldTickets { get; set; }

        private Trip? _selectedTrip;
        public Trip? SelectedTrip
        {
            get => _selectedTrip;
            set { _selectedTrip = value; OnPropertyChanged(); }
        }

        private string _passengerName = string.Empty;
        public string PassengerName
        {
            get => _passengerName;
            set { _passengerName = value; OnPropertyChanged(); }
        }

        public ICommand SellTicketCommand { get; }
        public ICommand ReportCommand { get; }
        public ICommand SaveChangesCommand { get; }

        public MainViewModel()
        {
            Trips = new ObservableCollection<Trip>();
            Buses = new ObservableCollection<Bus>();
            Routes = new ObservableCollection<Route>();
            Drivers = new ObservableCollection<Driver>();
            SoldTickets = new ObservableCollection<Ticket>();

            SellTicketCommand = new RelayCommand(SellTicket);
            ReportCommand = new RelayCommand(GenerateReport);
            SaveChangesCommand = new RelayCommand(SaveChanges);

            LoadData();
        }

        private void LoadData()
        {
            using var context = new AppDbContext();

            Trips.Clear();
            var dbTrips = context.Trips.Include(t => t.Route).Include(t => t.Bus).OrderBy(t => t.DepartureDate).ToList();
            foreach (var trip in dbTrips) Trips.Add(trip);

            Buses.Clear();
            var dbBuses = context.Buses.ToList();
            foreach (var bus in dbBuses) Buses.Add(bus);

            Routes.Clear();
            var dbRoutes = context.Routes.ToList();
            foreach (var route in dbRoutes) Routes.Add(route);

            Drivers.Clear();
            var dbDrivers = context.Drivers.ToList();
            foreach (var driver in dbDrivers) Drivers.Add(driver);

            SoldTickets.Clear();
            var dbTickets = context.Tickets.Include(t => t.Trip).Include(t => t.Passenger).ToList();
            foreach (var t in dbTickets) SoldTickets.Add(t);
        }

        private void SaveChanges(object? parameter)
        {
            try
            {
                using var context = new AppDbContext();

                foreach (var bus in Buses) { context.Buses.Update(bus); }
                foreach (var route in Routes) { context.Routes.Update(route); }
                foreach (var driver in Drivers) { context.Drivers.Update(driver); }
                foreach (var trip in Trips) { context.Trips.Update(trip); }

                context.SaveChanges();
                MessageBox.Show("данные сохранены");
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("ошибка: " + ex.Message);
            }
        }

        private void SellTicket(object? parameter)
        {
            if (SelectedTrip == null) { MessageBox.Show("выберите рейс"); return; }
            if (string.IsNullOrWhiteSpace(PassengerName)) { MessageBox.Show("введите фио"); return; }

            try
            {
                using var context = new AppDbContext();

                var newUser = new User
                {
                    Login = "user_" + Guid.NewGuid().ToString().Substring(0, 8),
                    Password = "123",
                    Role = "PASSENGER"
                };
                context.Users.Add(newUser);
                context.SaveChanges();

                var newPassenger = new Passenger
                {
                    UserId = newUser.Id,
                    FullName = PassengerName,
                    PassportData = "0000 000000",
                    Phone = "+7-000-000-00-00"
                };
                context.Passengers.Add(newPassenger);
                context.SaveChanges();

                var newTicket = new Ticket
                {
                    TripId = SelectedTrip.Id,
                    PassengerId = newPassenger.UserId,
                    TicketNumber = "TK-" + Guid.NewGuid().ToString().Substring(0, 8),
                    SeatNumber = new Random().Next(1, 20) + "A",
                    SaleDate = DateTime.UtcNow,
                    FinalPrice = SelectedTrip.TicketPrice,
                    TicketStatus = "SOLD"
                };
                context.Tickets.Add(newTicket);
                context.SaveChanges();

                MessageBox.Show($"билет продан на имя {newPassenger.FullName}");
                PassengerName = string.Empty;
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("ошибка продажи: " + ex.Message + "\n\nДетали: " + ex.InnerException?.Message);
            }
        }

        private void GenerateReport(object? parameter)
        {
            using var context = new AppDbContext();
            var today = DateTime.UtcNow.Date;

            var reportData = context.Tickets
                .Include(t => t.Trip)
                .Where(t => t.SaleDate.Date == today)
                .GroupBy(t => t.Trip!.TripNumber)
                .Select(g => new
                {
                    TripNum = g.Key,
                    Count = g.Count(),
                    TotalSum = g.Sum(t => t.FinalPrice)
                })
                .ToList();

            if (!reportData.Any())
            {
                MessageBox.Show("сегодня билеты не продавались");
                return;
            }

            string report = "отчет за сегодня:\n\n";
            foreach (var item in reportData)
            {
                report += $"рейс {item.TripNum}: продано {item.Count} шт. на сумму {item.TotalSum} руб.\n";
            }

            MessageBox.Show(report);
        }
    }
}