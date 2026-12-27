using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusStationWPF.Models
{
    [Table("trips")]
    public class Trip
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("route_id")] public int RouteId { get; set; }
        [Column("bus_id")] public int BusId { get; set; }
        [Column("driver_id")] public int DriverId { get; set; }
        [Column("trip_number")] public string TripNumber { get; set; } = string.Empty;
        [Column("departure_date")] public DateTime DepartureDate { get; set; }
        [Column("departure_time")] public TimeSpan DepartureTime { get; set; }
        [Column("arrival_time")] public TimeSpan ArrivalTime { get; set; }
        [Column("ticket_price")] public decimal TicketPrice { get; set; }
        [Column("trip_status")] public string TripStatus { get; set; } = "PLANNED";

        public Route? Route { get; set; }
        public Bus? Bus { get; set; }
    }

    [Table("routes")]
    public class Route
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("route_code")] public string RouteCode { get; set; } = string.Empty;
        [Column("departure_point")] public string DeparturePoint { get; set; } = string.Empty;
        [Column("destination_point")] public string DestinationPoint { get; set; } = string.Empty;
        [Column("distance")] public decimal Distance { get; set; }
    }

    [Table("buses")]
    public class Bus
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("plate_number")] public string PlateNumber { get; set; } = string.Empty;
        [Column("model")] public string Model { get; set; } = string.Empty;
        [Column("capacity")] public int Capacity { get; set; }
    }

    [Table("users")]
    public class User
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("login")] public string Login { get; set; } = string.Empty;
        [Column("password")] public string Password { get; set; } = string.Empty;
        [Column("role")] public string Role { get; set; } = string.Empty;
        [Column("is_blocked")] public bool IsBlocked { get; set; }
    }

    [Table("passengers")]
    public class Passenger
    {
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        [Key][Column("user_id")] public int UserId { get; set; }
        [Column("full_name")] public string FullName { get; set; } = string.Empty;
        [Column("passport_data")] public string PassportData { get; set; } = string.Empty;
        [Column("phone")] public string Phone { get; set; } = string.Empty;
    }

    [Table("drivers")]
    public class Driver
    {
        [Key][Column("user_id")] public int UserId { get; set; }
        [Column("personnel_number")] public string PersonnelNumber { get; set; } = string.Empty;
        [Column("phone")] public string Phone { get; set; } = string.Empty;
    }

    [Table("tickets")]
    public class Ticket
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("trip_id")] public int TripId { get; set; }
        [Column("passenger_id")] public int? PassengerId { get; set; }
        [Column("ticket_number")] public string TicketNumber { get; set; } = string.Empty;
        [Column("seat_number")] public string SeatNumber { get; set; } = string.Empty;
        [Column("sale_date")] public DateTime SaleDate { get; set; }
        [Column("final_price")] public decimal FinalPrice { get; set; }
        [Column("ticket_status")] public string TicketStatus { get; set; } = string.Empty;
        [Column("stop_from_id")] public int? StopFromId { get; set; }
        [Column("stop_to_id")] public int? StopToId { get; set; }
        [Column("discount_type")] public string DiscountType { get; set; } = "NONE";
        [Column("baggage_count")] public int BaggageCount { get; set; }

        [Column("booked_until")] public DateTime? BookedUntil { get; set; }

        public Trip? Trip { get; set; }
        public Passenger? Passenger { get; set; }
        public RouteStop? StopFrom { get; set; }
        public RouteStop? StopTo { get; set; }
    }

    [Table("stops")]
    public class Stop
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("name")] public string Name { get; set; } = string.Empty;
        [Column("address")] public string Address { get; set; } = string.Empty;
    }

    [Table("routestops")]
    public class RouteStop
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("route_id")] public int RouteId { get; set; }
        [Column("stop_id")] public int StopId { get; set; }
        [Column("order_number")] public int OrderNumber { get; set; }
        [Column("kilometers_from_start")] public decimal KilometersFromStart { get; set; }
        [Column("arrival_time")] public TimeSpan? ArrivalTime { get; set; }

        public Stop? Stop { get; set; }
    }

    [Table("audit_logs")]
    public class AuditLog
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("user_login")] public string UserLogin { get; set; } = string.Empty;
        [Column("action")] public string Action { get; set; } = string.Empty;
        [Column("entity")] public string? Entity { get; set; }
        [Column("entity_id")] public int? EntityId { get; set; }
        [Column("details")] public string? Details { get; set; }
        [Column("created_at")] public DateTime CreatedAt { get; set; }
    }

    [Table("payments")]
    public class Payment
    {
        [Key][Column("id")] public int Id { get; set; }
        [Column("ticket_id")] public int TicketId { get; set; }
        [Column("amount")] public decimal Amount { get; set; }
        [Column("method")] public string Method { get; set; } = "CARD";
        [Column("status")] public string Status { get; set; } = "PENDING";
        [Column("paid_at")] public DateTime? PaidAt { get; set; }

        public Ticket? Ticket { get; set; }
    }

}