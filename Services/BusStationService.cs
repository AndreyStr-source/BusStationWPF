using BusStationWPF.Data;
using BusStationWPF.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BusStationWPF.Services
{
    public class BusStationService : IBusStationService
    {
        private readonly AppDbContext _context;

        public BusStationService()
        {
            _context = new AppDbContext();
        }

        public BusStationService(AppDbContext context)
        {
            _context = context;
        }

        public List<Trip> GetTrips()
        {
            return _context.Trips
                .Include(t => t.Route)
                .Include(t => t.Bus)
                .AsNoTracking()
                .OrderBy(t => t.DepartureDate)
                .ThenBy(t => t.DepartureTime)
                .ToList();
        }

        public List<Trip> SearchTrips(string query, DateTime? date)
        {
            var q = _context.Trips
                .Include(t => t.Route)
                .Include(t => t.Bus)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query))
            {
                query = query.Trim().ToLower();
                q = q.Where(t =>
                    t.TripNumber.ToLower().Contains(query) ||
                    (t.Route != null && t.Route.DeparturePoint.ToLower().Contains(query)) ||
                    (t.Route != null && t.Route.DestinationPoint.ToLower().Contains(query)));
            }

            if (date.HasValue)
                q = q.Where(t => t.DepartureDate.Date == date.Value.Date);

            return q.OrderBy(t => t.DepartureDate).ThenBy(t => t.DepartureTime).ToList();
        }

        public List<Bus> GetBuses()
        {
            return _context.Buses.AsNoTracking().ToList();
        }

        public List<Route> GetRoutes()
        {
            return _context.Routes.AsNoTracking().ToList();
        }

        public List<Driver> GetDrivers()
        {
            return _context.Drivers.AsNoTracking().ToList();
        }

        public List<Ticket> GetTickets()
        {
            return _context.Tickets
                .Include(t => t.Trip)
                .Include(t => t.Passenger)
                .Include(t => t.StopFrom).ThenInclude(rs => rs.Stop)
                .Include(t => t.StopTo).ThenInclude(rs => rs.Stop)
                .AsNoTracking()
                .ToList();
        }

        public List<Ticket> GetTicketsByPassenger(int passengerId)
        {
            return _context.Tickets
                .Include(t => t.Trip).ThenInclude(tr => tr.Route)
                .Include(t => t.StopFrom).ThenInclude(rs => rs.Stop)
                .Include(t => t.StopTo).ThenInclude(rs => rs.Stop)
                .Where(t => t.PassengerId == passengerId)
                .AsNoTracking()
                .ToList();
        }

        public List<User> GetUsers()
        {
            return _context.Users.AsNoTracking().ToList();
        }

        public List<AuditLog> GetAuditLogs()
        {
            return _context.AuditLogs
                .AsNoTracking()
                .OrderByDescending(a => a.CreatedAt)
                .Take(200)
                .ToList();
        }

        public void SaveChanges(List<Bus> buses, List<Route> routes, List<Driver> drivers, List<Trip> trips)
        {
            foreach (var trip in trips)
            {
                if (!_context.Routes.Any(r => r.Id == trip.RouteId))
                    throw new InvalidOperationException($"Маршрут с ID {trip.RouteId} не существует (рейс {trip.TripNumber})");

                if (!_context.Buses.Any(b => b.Id == trip.BusId))
                    throw new InvalidOperationException($"Автобус с ID {trip.BusId} не существует (рейс {trip.TripNumber})");

                if (!_context.Drivers.Any(d => d.UserId == trip.DriverId))
                    throw new InvalidOperationException($"Водитель с ID {trip.DriverId} не существует (рейс {trip.TripNumber})");

                var conflict = ValidateTripConflicts(trip, trip.Id);
                if (conflict != null)
                    throw new InvalidOperationException(conflict);
            }

            foreach (var bus in buses)
            {
                var existing = _context.Buses.Find(bus.Id);
                if (existing != null)
                    _context.Entry(existing).CurrentValues.SetValues(bus);
                else
                    _context.Buses.Add(bus);
            }

            foreach (var route in routes)
            {
                var existing = _context.Routes.Find(route.Id);
                if (existing != null)
                    _context.Entry(existing).CurrentValues.SetValues(route);
                else
                    _context.Routes.Add(route);
            }

            foreach (var driver in drivers)
            {
                var existing = _context.Drivers.Find(driver.UserId);
                if (existing != null)
                    _context.Entry(existing).CurrentValues.SetValues(driver);
            }

            foreach (var trip in trips)
            {
                trip.DepartureDate = DateTime.SpecifyKind(trip.DepartureDate, DateTimeKind.Unspecified);

                var existing = _context.Trips.Find(trip.Id);
                if (existing != null)
                    _context.Entry(existing).CurrentValues.SetValues(trip);
                else
                    _context.Trips.Add(trip);
            }

            _context.SaveChanges();
            AddAudit("admin", "SAVE_REFERENCES", "trips", null, "сохранение справочников");
        }

        public string? ValidateTripConflicts(Trip trip, int? excludeTripId)
        {
            var query = _context.Trips.Include(t => t.Bus).AsQueryable();

            if (excludeTripId.HasValue)
                query = query.Where(t => t.Id != excludeTripId.Value);

            query = query.Where(t => t.DepartureDate.Date == trip.DepartureDate.Date);

            var others = query.ToList();

            foreach (var o in others)
            {
                bool timeOverlap = trip.DepartureTime < o.ArrivalTime && trip.ArrivalTime > o.DepartureTime;
                if (!timeOverlap) continue;

                if (o.DriverId == trip.DriverId)
                    return $"Водитель уже назначен на рейс {o.TripNumber} в это время";
                if (o.BusId == trip.BusId)
                    return $"Автобус уже занят на рейсе {o.TripNumber} в это время";
            }

            var bus = _context.Buses.Find(trip.BusId);
            if (bus != null)
            {
                var sold = GetSoldSeats(trip.Id).Count;
                if (sold > bus.Capacity)
                    return $"Продано {sold} мест, а автобус вмещает {bus.Capacity}";
            }

            return null;
        }

        public bool CanDeleteRoute(int routeId)
        {
            return !_context.Trips.Any(t => t.RouteId == routeId);
        }

        public bool CanDeleteBus(int busId)
        {
            return !_context.Trips.Any(t => t.BusId == busId);
        }

        public void DeleteRoute(int routeId)
        {
            if (!CanDeleteRoute(routeId))
                throw new InvalidOperationException("Нельзя удалить маршрут: на него назначены рейсы");

            var route = _context.Routes.Find(routeId);
            if (route == null) return;

            _context.Routes.Remove(route);
            _context.SaveChanges();
            AddAudit("admin", "DELETE_ROUTE", "routes", routeId, route.RouteCode);
        }

        public void DeleteBus(int busId)
        {
            if (!CanDeleteBus(busId))
                throw new InvalidOperationException("Нельзя удалить автобус: на него назначены рейсы");

            var bus = _context.Buses.Find(busId);
            if (bus == null) return;

            _context.Buses.Remove(bus);
            _context.SaveChanges();
            AddAudit("admin", "DELETE_BUS", "buses", busId, bus.PlateNumber);
        }

        public List<Stop> GetStops()
        {
            return _context.Stops.AsNoTracking().OrderBy(s => s.Name).ToList();
        }

        public Stop AddStop(string name, string address)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Название остановки обязательно");

            if (_context.Stops.Any(s => s.Name == name))
                throw new InvalidOperationException("Остановка с таким названием уже существует");

            var stop = new Stop { Name = name, Address = address };
            _context.Stops.Add(stop);
            _context.SaveChanges();
            AddAudit("admin", "ADD_STOP", "stops", stop.Id, name);
            return stop;
        }

        public List<RouteStop> GetRouteStops(int routeId)
        {
            return _context.RouteStops
                .Include(rs => rs.Stop)
                .Where(rs => rs.RouteId == routeId)
                .OrderBy(rs => rs.OrderNumber)
                .AsNoTracking()
                .ToList();
        }

        public Route SaveRoute(Route route, List<RouteStop> stops)
        {
            if (string.IsNullOrWhiteSpace(route.RouteCode))
                throw new InvalidOperationException("Код маршрута обязателен");

            if (string.IsNullOrWhiteSpace(route.DeparturePoint) || string.IsNullOrWhiteSpace(route.DestinationPoint))
                throw new InvalidOperationException("Пункты отправления и прибытия обязательны");

            if (route.Distance <= 0)
                throw new InvalidOperationException("Расстояние должно быть больше нуля");

            if (_context.Routes.Any(r => r.RouteCode == route.RouteCode && r.Id != route.Id))
                throw new InvalidOperationException("Маршрут с таким кодом уже существует");

            if (stops != null && stops.Count > 0)
            {
                var ordered = stops.OrderBy(s => s.KilometersFromStart).ToList();

                for (int i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].KilometersFromStart == ordered[i - 1].KilometersFromStart)
                        throw new InvalidOperationException("Остановки не должны иметь одинаковое расстояние от начала маршрута");
                }

                if (ordered.Any(s => s.KilometersFromStart < 0 || s.KilometersFromStart > route.Distance))
                    throw new InvalidOperationException("Расстояние остановки должно быть в диапазоне от 0 до длины маршрута");

                foreach (var s in ordered)
                {
                    if (!_context.Stops.Any(st => st.Id == s.StopId))
                        throw new InvalidOperationException($"Остановка с ID {s.StopId} не найдена");
                }
            }

            bool isNew = route.Id == 0;

            if (isNew)
            {
                _context.Routes.Add(route);
                _context.SaveChanges();

                if (stops != null && stops.Count > 0)
                {
                    var ordered = stops.OrderBy(s => s.KilometersFromStart).ToList();
                    for (int i = 0; i < ordered.Count; i++)
                    {
                        _context.RouteStops.Add(new RouteStop
                        {
                            RouteId = route.Id,
                            StopId = ordered[i].StopId,
                            OrderNumber = i + 1,
                            KilometersFromStart = ordered[i].KilometersFromStart,
                            ArrivalTime = ordered[i].ArrivalTime
                        });
                    }
                    _context.SaveChanges();
                }

                AddAudit("admin", "ADD_ROUTE", "routes", route.Id, route.RouteCode);
            }
            else
            {
                var existing = _context.Routes.Find(route.Id);
                if (existing == null)
                    throw new InvalidOperationException("Маршрут не найден");

                _context.Entry(existing).CurrentValues.SetValues(route);
                _context.SaveChanges();

                var oldStops = _context.RouteStops.Where(rs => rs.RouteId == route.Id).ToList();
                _context.RouteStops.RemoveRange(oldStops);
                _context.SaveChanges();

                if (stops != null && stops.Count > 0)
                {
                    var ordered = stops.OrderBy(s => s.KilometersFromStart).ToList();
                    for (int i = 0; i < ordered.Count; i++)
                    {
                        _context.RouteStops.Add(new RouteStop
                        {
                            RouteId = route.Id,
                            StopId = ordered[i].StopId,
                            OrderNumber = i + 1,
                            KilometersFromStart = ordered[i].KilometersFromStart,
                            ArrivalTime = ordered[i].ArrivalTime
                        });
                    }
                    _context.SaveChanges();
                }

                AddAudit("admin", "EDIT_ROUTE", "routes", route.Id, route.RouteCode);
            }

            return route;
        }

        public Trip SaveTrip(Trip trip)
        {
            if (string.IsNullOrWhiteSpace(trip.TripNumber))
                throw new InvalidOperationException("Номер рейса обязателен");

            if (_context.Trips.Any(t => t.TripNumber == trip.TripNumber && t.Id != trip.Id))
                throw new InvalidOperationException("Рейс с таким номером уже существует");

            if (trip.TicketPrice <= 0)
                throw new InvalidOperationException("Цена должна быть больше нуля");

            if (trip.DepartureTime >= trip.ArrivalTime)
                throw new InvalidOperationException("Время прибытия должно быть позже времени отправления");

            if (!_context.Routes.Any(r => r.Id == trip.RouteId))
                throw new InvalidOperationException("Маршрут не найден");

            if (!_context.Buses.Any(b => b.Id == trip.BusId))
                throw new InvalidOperationException("Автобус не найден");

            if (!_context.Drivers.Any(d => d.UserId == trip.DriverId))
                throw new InvalidOperationException("Водитель не найден");

            var conflict = ValidateTripConflicts(trip, trip.Id == 0 ? (int?)null : trip.Id);
            if (conflict != null)
                throw new InvalidOperationException(conflict);

            trip.DepartureDate = DateTime.SpecifyKind(trip.DepartureDate, DateTimeKind.Unspecified);

            if (trip.Id == 0)
            {
                trip.TripStatus = "PLANNED";
                _context.Trips.Add(trip);
                _context.SaveChanges();
                AddAudit("admin", "ADD_TRIP", "trips", trip.Id, trip.TripNumber);
            }
            else
            {
                var existing = _context.Trips.Find(trip.Id);
                if (existing == null) throw new InvalidOperationException("Рейс не найден");

                trip.TripStatus = existing.TripStatus;
                _context.Entry(existing).CurrentValues.SetValues(trip);
                _context.SaveChanges();
                AddAudit("admin", "EDIT_TRIP", "trips", trip.Id, trip.TripNumber);
            }

            return trip;
        }

        public string SellTicket(int tripId, string passengerName, decimal price, int stopFromId, int stopToId, string discountType, int baggageCount)
        {
            var newUser = new User
            {
                Login = "user_" + Guid.NewGuid().ToString().Substring(0, 8),
                Password = "123",
                Role = "PASSENGER"
            };
            _context.Users.Add(newUser);
            _context.SaveChanges();

            var newPassenger = new Passenger
            {
                UserId = newUser.Id,
                FullName = passengerName,
                PassportData = "0000 000000",
                Phone = "+7-000-000-00-00"
            };
            _context.Passengers.Add(newPassenger);
            _context.SaveChanges();

            var seatNumber = new Random().Next(1, 20) + "A";
            if (_context.Tickets.Any(t => t.TripId == tripId && t.SeatNumber == seatNumber && (t.TicketStatus == "SOLD" || t.TicketStatus == "BOOKED")))
                throw new InvalidOperationException("Это место уже занято");

            var newTicket = new Ticket
            {
                TripId = tripId,
                PassengerId = newPassenger.UserId,
                TicketNumber = "TK-" + Guid.NewGuid().ToString().Substring(0, 8),
                SeatNumber = seatNumber,
                SaleDate = DateTime.UtcNow,
                FinalPrice = price,
                TicketStatus = "SOLD",
                StopFromId = stopFromId,
                StopToId = stopToId,
                DiscountType = discountType,
                BaggageCount = baggageCount
            };
            _context.Tickets.Add(newTicket);
            _context.SaveChanges();
            AddAudit("cashier", "SELL_TICKET", "tickets", newTicket.Id, $"рейс {tripId}, место {seatNumber}, льгота {discountType}, багаж {baggageCount}");

            return newPassenger.FullName;
        }

        public void BuyTicket(int tripId, int seatNumber, int passengerId, decimal price, int stopFromId, int stopToId, string discountType, int baggageCount)
        {
            var seat = seatNumber + "A";

            var fromStop = _context.RouteStops.FirstOrDefault(rs => rs.Id == stopFromId);
            var toStop = _context.RouteStops.FirstOrDefault(rs => rs.Id == stopToId);
            if (fromStop == null || toStop == null)
                throw new InvalidOperationException("Остановки не найдены");

            decimal fromKm = fromStop.KilometersFromStart;
            decimal toKm = toStop.KilometersFromStart;
            if (fromKm >= toKm)
                throw new InvalidOperationException("Конечная остановка должна быть дальше начальной");

            var occupied = GetOccupiedSeatsOnSegment(tripId, fromKm, toKm);
            if (occupied.Contains(seatNumber))
                throw new InvalidOperationException("Это место уже занято на выбранном участке");

            var bus = _context.Trips.Include(t => t.Bus).FirstOrDefault(t => t.Id == tripId)?.Bus;
            if (bus != null)
            {
                var occupiedCount = _context.Tickets.Count(t => t.TripId == tripId
                    && (t.TicketStatus == "SOLD" || t.TicketStatus == "BOOKED"));
                if (occupiedCount >= bus.Capacity)
                    throw new InvalidOperationException("На этот рейс больше нет свободных мест");
            }
            var ticket = new Ticket
            {
                TripId = tripId,
                PassengerId = passengerId,
                TicketNumber = "TK-" + Guid.NewGuid().ToString().Substring(0, 8),
                SeatNumber = seat,
                SaleDate = DateTime.UtcNow,
                FinalPrice = price,
                TicketStatus = "SOLD",
                StopFromId = stopFromId,
                StopToId = stopToId,
                DiscountType = discountType,
                BaggageCount = baggageCount
            };

            _context.Tickets.Add(ticket);
            _context.SaveChanges();
            AddAudit("passenger", "BUY_TICKET", "tickets", ticket.Id, $"рейс {tripId}, место {seat}, льгота {discountType}, багаж {baggageCount}");
        }

        public void ReturnTicket(int ticketId)
        {
            var ticket = _context.Tickets.Find(ticketId);
            if (ticket == null) throw new InvalidOperationException("Билет не найден");
            if (ticket.TicketStatus == "RETURNED") return;

            ticket.TicketStatus = "RETURNED";
            _context.SaveChanges();
            AddAudit("cashier", "RETURN_TICKET", "tickets", ticketId, $"возврат билета {ticket.TicketNumber}");
        }
        public List<int> GetOccupiedSeatsOnSegment(int tripId, decimal fromKm, decimal toKm)
        {
            var tickets = _context.Tickets
                .Include(t => t.StopFrom)
                .Include(t => t.StopTo)
                .Where(t => t.TripId == tripId && (t.TicketStatus == "SOLD" || t.TicketStatus == "BOOKED"))
                .AsNoTracking()
                .ToList();

            var occupied = new List<int>();

            foreach (var t in tickets)
            {
                decimal existFrom = 0;
                decimal existTo = decimal.MaxValue;

                if (t.StopFromId.HasValue && t.StopToId.HasValue
                    && t.StopFrom != null && t.StopTo != null)
                {
                    existFrom = t.StopFrom.KilometersFromStart;
                    existTo = t.StopTo.KilometersFromStart;
                }

                // пересечение интервалов: [fromKm; toKm] и [existFrom; existTo]
                bool overlap = fromKm < existTo && toKm > existFrom;
                if (!overlap) continue;

                var n = SeatNumberParser.Parse(t.SeatNumber);
                if (n.HasValue) occupied.Add(n.Value);
            }

            return occupied;
        }
        public List<int> GetSoldSeats(int tripId)
        {
            var tickets = _context.Tickets
                .Where(t => t.TripId == tripId && (t.TicketStatus == "SOLD" || t.TicketStatus == "BOOKED"))
                .AsNoTracking()
                .ToList();

            var soldSeats = new List<int>();
            foreach (var t in tickets)
            {
                var n = SeatNumberParser.Parse(t.SeatNumber);
                if (n.HasValue) soldSeats.Add(n.Value);
            }
            return soldSeats;
        }

        public void ChangeTripStatus(int tripId, string newStatus)
        {
            var trip = _context.Trips.Find(tripId);
            if (trip == null) throw new InvalidOperationException("Рейс не найден");
            trip.TripStatus = newStatus;
            _context.SaveChanges();
            AddAudit("cashier", "CHANGE_TRIP_STATUS", "trips", tripId, $"статус {newStatus}");
        }

        public void CancelTrip(int tripId)
        {
            var trip = _context.Trips.Find(tripId);
            if (trip == null) throw new InvalidOperationException("Рейс не найден");

            trip.TripStatus = "CANCELLED";

            var tickets = _context.Tickets
                .Where(t => t.TripId == tripId && (t.TicketStatus == "SOLD" || t.TicketStatus == "BOOKED"))
                .ToList();

            foreach (var ticket in tickets)
                ticket.TicketStatus = "RETURNED";

            _context.SaveChanges();
            AddAudit("cashier", "CANCEL_TRIP", "trips", tripId, $"отменён рейс, возвращено билетов: {tickets.Count}");
        }

        public User? Authenticate(string login, string password)
        {
            var user = _context.Users.AsNoTracking()
                .FirstOrDefault(u => u.Login == login && u.Password == password);
            if (user != null && user.IsBlocked)
                throw new InvalidOperationException("Пользователь заблокирован");
            return user;
        }

        public bool RegisterPassenger(string login, string password, string fullName)
        {
            if (_context.Users.Any(u => u.Login == login)) return false;

            var newUser = new User { Login = login, Password = password, Role = "PASSENGER" };
            _context.Users.Add(newUser);
            _context.SaveChanges();

            var newPassenger = new Passenger
            {
                UserId = newUser.Id,
                FullName = fullName,
                PassportData = "0000 000000",
                Phone = "+7-000-000-00-00"
            };
            _context.Passengers.Add(newPassenger);
            _context.SaveChanges();
            return true;
        }

        public bool AddDriver(string login, string password, string personnelNumber, string phone)
        {
            if (_context.Users.Any(u => u.Login == login)) return false;
            if (_context.Drivers.Any(d => d.PersonnelNumber == personnelNumber)) return false;

            var newUser = new User { Login = login, Password = password, Role = "DRIVER" };
            _context.Users.Add(newUser);
            _context.SaveChanges();

            var newDriver = new Driver
            {
                UserId = newUser.Id,
                PersonnelNumber = personnelNumber,
                Phone = phone
            };
            _context.Drivers.Add(newDriver);
            _context.SaveChanges();

            AddAudit("admin", "ADD_DRIVER", "drivers", newDriver.UserId, $"{login}, {personnelNumber}");
            return true;
        }

        public void ChangePassword(int userId, string oldPassword, string newPassword)
        {
            var user = _context.Users.Find(userId);
            if (user == null) throw new InvalidOperationException("Пользователь не найден");
            if (user.Password != oldPassword) throw new InvalidOperationException("Старый пароль неверный");
            user.Password = newPassword;
            _context.SaveChanges();
            AddAudit(user.Login, "CHANGE_PASSWORD", "users", userId, null);
        }

        public void SetUserBlocked(int userId, bool blocked)
        {
            var user = _context.Users.Find(userId);
            if (user == null) throw new InvalidOperationException("Пользователь не найден");
            user.IsBlocked = blocked;
            _context.SaveChanges();
            AddAudit("admin", blocked ? "BLOCK_USER" : "UNBLOCK_USER", "users", userId, user.Login);
        }

        public int GetPassengerIdByUserId(int userId)
        {
            return _context.Passengers.AsNoTracking()
                .FirstOrDefault(p => p.UserId == userId)?.UserId ?? 0;
        }

        public string GenerateReport()
        {
            return GenerateReportForPeriod(DateTime.UtcNow.Date, DateTime.UtcNow.Date);
        }

        public string GenerateReportForPeriod(DateTime from, DateTime to)
        {
            var startUtc = DateTime.SpecifyKind(from.Date, DateTimeKind.Utc);
            var endUtc = DateTime.SpecifyKind(to.Date.AddDays(1), DateTimeKind.Utc);

            var reportData = _context.Tickets
                .Include(t => t.Trip)
                .AsNoTracking()
                .Where(t => t.SaleDate >= startUtc && t.SaleDate < endUtc && t.TicketStatus == "SOLD")
                .GroupBy(t => t.Trip!.TripNumber)
                .Select(g => new
                {
                    TripNum = g.Key,
                    Count = g.Count(),
                    TotalSum = g.Sum(t => t.FinalPrice)
                })
                .ToList();

            if (!reportData.Any()) return "за период билеты не продавались";

            var sb = new StringBuilder();
            sb.AppendLine($"отчёт с {from:dd.MM.yyyy} по {to:dd.MM.yyyy}:");
            sb.AppendLine();
            foreach (var item in reportData)
                sb.AppendLine($"рейс {item.TripNum}: продано {item.Count} шт. на сумму {item.TotalSum:N2} руб.");

            return sb.ToString();
        }

        public void ExportReportToCsv(DateTime from, DateTime to, string path)
        {
            var startUtc = DateTime.SpecifyKind(from.Date, DateTimeKind.Utc);
            var endUtc = DateTime.SpecifyKind(to.Date.AddDays(1), DateTimeKind.Utc);

            var rows = _context.Tickets
                .Include(t => t.Trip).ThenInclude(tr => tr.Route)
                .Include(t => t.Passenger)
                .AsNoTracking()
                .Where(t => t.SaleDate >= startUtc && t.SaleDate < endUtc)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("ticket_number;trip_number;route;passenger;seat;price;status;sale_date;discount;baggage");
            foreach (var t in rows)
            {
                sb.AppendLine($"{t.TicketNumber};{t.Trip?.TripNumber};{t.Trip?.Route?.DeparturePoint}-{t.Trip?.Route?.DestinationPoint};{t.Passenger?.FullName};{t.SeatNumber};{t.FinalPrice};{t.TicketStatus};{t.SaleDate:yyyy-MM-dd HH:mm};{t.DiscountType};{t.BaggageCount}");
            }

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        public void BookTicket(int tripId, int seatNumber, int passengerId, decimal price,
                       int stopFromId, int stopToId, string discountType, int baggageCount)
        {
            var seat = seatNumber + "A";

            var fromStop = _context.RouteStops.FirstOrDefault(rs => rs.Id == stopFromId);
            var toStop = _context.RouteStops.FirstOrDefault(rs => rs.Id == stopToId);
            if (fromStop == null || toStop == null)
                throw new InvalidOperationException("Остановки не найдены");

            decimal fromKm = fromStop.KilometersFromStart;
            decimal toKm = toStop.KilometersFromStart;
            if (fromKm >= toKm)
                throw new InvalidOperationException("Конечная остановка должна быть дальше начальной");

            var occupied = GetOccupiedSeatsOnSegment(tripId, fromKm, toKm);
            if (occupied.Contains(seatNumber))
                throw new InvalidOperationException("Это место уже занято на выбранном участке");

            var tripBus = _context.Trips.Include(t => t.Bus).FirstOrDefault(t => t.Id == tripId)?.Bus;
            if (tripBus != null)
            {
                var occupiedCount = _context.Tickets.Count(t => t.TripId == tripId
                    && (t.TicketStatus == "SOLD" || t.TicketStatus == "BOOKED"));
                if (occupiedCount >= tripBus.Capacity)
                    throw new InvalidOperationException("На этот рейс больше нет свободных мест");
            }

            var ticket = new Ticket
            {
                TripId = tripId,
                PassengerId = passengerId,
                TicketNumber = "TK-" + Guid.NewGuid().ToString().Substring(0, 8),
                SeatNumber = seat,
                SaleDate = DateTime.UtcNow,
                FinalPrice = price,
                TicketStatus = "BOOKED",
                BookedUntil = DateTime.UtcNow.AddMinutes(30),
                StopFromId = stopFromId,
                StopToId = stopToId,
                DiscountType = discountType,
                BaggageCount = baggageCount
            };

            _context.Tickets.Add(ticket);
            _context.SaveChanges();
            AddAudit("passenger", "BOOK_TICKET", "tickets", ticket.Id,
                $"рейс {tripId}, место {seat}, бронь до {ticket.BookedUntil:HH:mm}");
        }

        public void PayTicket(int ticketId, string method)
        {
            var ticket = _context.Tickets.Find(ticketId);
            if (ticket == null) throw new InvalidOperationException("Билет не найден");

            if (ticket.TicketStatus == "SOLD") throw new InvalidOperationException("Билет уже оплачен");
            if (ticket.TicketStatus == "CANCELLED") throw new InvalidOperationException("Билет отменён");
            if (ticket.TicketStatus != "BOOKED") throw new InvalidOperationException("Оплатить можно только бронь");

            if (ticket.BookedUntil.HasValue && ticket.BookedUntil.Value < DateTime.UtcNow)
            {
                ticket.TicketStatus = "CANCELLED";
                _context.SaveChanges();
                throw new InvalidOperationException("Срок брони истёк");
            }

            var payment = new Payment
            {
                TicketId = ticket.Id,
                Amount = ticket.FinalPrice,
                Method = method,
                Status = "SUCCESS",
                PaidAt = DateTime.UtcNow
            };

            _context.Payments.Add(payment);
            ticket.TicketStatus = "SOLD";
            ticket.SaleDate = DateTime.UtcNow;
            ticket.BookedUntil = null;

            _context.SaveChanges();
            AddAudit("passenger", "PAY_TICKET", "tickets", ticket.Id,
                $"билет {ticket.TicketNumber}, способ {method}, сумма {ticket.FinalPrice}");
        }

        public void ExpireBookings()
        {
            var now = DateTime.UtcNow;
            var expired = _context.Tickets
                .Where(t => t.TicketStatus == "BOOKED"
                         && t.BookedUntil != null
                         && t.BookedUntil < now)
                .ToList();

            if (!expired.Any()) return;

            foreach (var t in expired)
            {
                t.TicketStatus = "CANCELLED";
                t.BookedUntil = null;
            }

            _context.SaveChanges();
            AddAudit("system", "EXPIRE_BOOKINGS", "tickets", null,
                $"снято броней: {expired.Count}");
        }

        public List<Payment> GetPaymentsByTicket(int ticketId)
        {
            return _context.Payments
                .Where(p => p.TicketId == ticketId)
                .AsNoTracking()
                .ToList();
        }
        private void AddAudit(string login, string action, string? entity, int? entityId, string? details)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                UserLogin = login,
                Action = action,
                Entity = entity,
                EntityId = entityId,
                Details = details,
                CreatedAt = DateTime.UtcNow
            });
            _context.SaveChanges();
        }

        
    }
}