using BusStationWPF.Models;
using System;
using System.Collections.Generic;

namespace BusStationWPF.Services
{
    public interface IBusStationService
    {
        List<Trip> GetTrips();
        List<Trip> SearchTrips(string query, DateTime? date);
        List<Bus> GetBuses();
        List<Route> GetRoutes();
        List<Driver> GetDrivers();
        List<Ticket> GetTickets();
        List<Ticket> GetTicketsByPassenger(int passengerId);
        List<User> GetUsers();
        List<AuditLog> GetAuditLogs();

        void SaveChanges(List<Bus> buses, List<Route> routes, List<Driver> drivers, List<Trip> trips);

        string SellTicket(int tripId, string passengerName, decimal price, int stopFromId, int stopToId, string discountType, int baggageCount);
        string GenerateReport();
        string GenerateReportForPeriod(DateTime from, DateTime to);
        void ExportReportToCsv(DateTime from, DateTime to, string path);

        User? Authenticate(string login, string password);
        bool RegisterPassenger(string login, string password, string fullName);
        bool AddDriver(string login, string password, string personnelNumber, string phone);
        void ChangePassword(int userId, string oldPassword, string newPassword);
        void SetUserBlocked(int userId, bool blocked);

        List<int> GetSoldSeats(int tripId);
        List<int> GetOccupiedSeatsOnSegment(int tripId, decimal fromKm, decimal toKm);
        List<RouteStop> GetRouteStops(int routeId);
        void BuyTicket(int tripId, int seatNumber, int passengerId, decimal price, int stopFromId, int stopToId, string discountType, int baggageCount);
        void BookTicket(int tripId, int seatNumber, int passengerId, decimal price, int stopFromId, int stopToId, string discountType, int baggageCount);
        void PayTicket(int ticketId, string method);
        void ExpireBookings();
        List<Payment> GetPaymentsByTicket(int ticketId);
        int GetPassengerIdByUserId(int userId);

        void ReturnTicket(int ticketId);
        void ChangeTripStatus(int tripId, string newStatus);
        void CancelTrip(int tripId);

        bool CanDeleteRoute(int routeId);
        bool CanDeleteBus(int busId);
        void DeleteRoute(int routeId);
        void DeleteBus(int busId);
        string? ValidateTripConflicts(Trip trip, int? excludeTripId);

        List<Stop> GetStops();
        Stop AddStop(string name, string address);
        Route SaveRoute(Route route, List<RouteStop> stops);

        Trip SaveTrip(Trip trip);
    }
}