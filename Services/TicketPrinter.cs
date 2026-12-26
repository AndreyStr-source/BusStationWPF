using BusStationWPF.Models;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace BusStationWPF.Services
{
    public class TicketPrinter
    {
        public void Print(Ticket ticket)
        {
            var doc = BuildDocument(ticket);

            var pd = new PrintDialog();
            if (pd.ShowDialog() == true)
            {
                pd.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,
                    $"Билет {ticket.TicketNumber}");
            }
        }

        private FlowDocument BuildDocument(Ticket ticket)
        {
            var doc = new FlowDocument
            {
                PagePadding = new Thickness(40),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12
            };

            doc.Blocks.Add(new Paragraph(new Run("АВТОВОКЗАЛ — БИЛЕТ"))
            {
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            });

            var table = new Table { CellSpacing = 0 };
            table.Columns.Add(new TableColumn { Width = new GridLength(180) });
            table.Columns.Add(new TableColumn());

            var rg = new TableRowGroup();

            void AddRow(string label, string value)
            {
                var row = new TableRow();
                row.Cells.Add(new TableCell(new Paragraph(new Run(label))
                {
                    FontWeight = FontWeights.SemiBold
                }));
                row.Cells.Add(new TableCell(new Paragraph(new Run(value))));
                rg.Rows.Add(row);
            }

            AddRow("Номер билета:", ticket.TicketNumber);
            AddRow("Рейс:", ticket.Trip?.TripNumber ?? "—");
            AddRow("Маршрут:", ticket.Trip?.Route != null
                ? $"{ticket.Trip.Route.DeparturePoint} → {ticket.Trip.Route.DestinationPoint}"
                : "—");
            AddRow("Отправление:", ticket.Trip != null
                ? $"{ticket.Trip.DepartureDate:dd.MM.yyyy} {ticket.Trip.DepartureTime:hh\\:mm}"
                : "—");
            AddRow("Откуда:", ticket.StopFrom?.Stop?.Name ?? "—");
            AddRow("Куда:", ticket.StopTo?.Stop?.Name ?? "—");
            AddRow("Пассажир:", ticket.Passenger?.FullName ?? "—");
            AddRow("Место:", ticket.SeatNumber);
            AddRow("Льгота:", ticket.DiscountType == "NONE" ? "нет" : ticket.DiscountType);
            AddRow("Багаж:", ticket.BaggageCount.ToString());
            AddRow("Цена:", $"{ticket.FinalPrice:N2} руб.");
            AddRow("Статус:", ticket.TicketStatus);
            AddRow("Дата продажи:", ticket.SaleDate.ToString("dd.MM.yyyy HH:mm"));

            table.RowGroups.Add(rg);
            doc.Blocks.Add(table);

            doc.Blocks.Add(new Paragraph(new Run("Счастливого пути!"))
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 25, 0, 0),
                FontStyle = FontStyles.Italic
            });

            return doc;
        }
    }
}