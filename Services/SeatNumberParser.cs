using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusStationWPF.Services
{
    public static class SeatNumberParser
    {
        public static int? Parse(string seatNumber)
        {
            if (string.IsNullOrWhiteSpace(seatNumber)) return null;
            var digits = new string(seatNumber.Where(char.IsDigit).ToArray());
            return int.TryParse(digits, out var n) ? n : (int?)null;
        }
    }
}