using System;
using System.Windows;
using BusStationWPF.Models;
using BusStationWPF.Services;

namespace BusStationWPF
{
    public partial class AddStopWindow : Window
    {
        public Stop? CreatedStop { get; private set; }

        public AddStopWindow()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var service = new BusStationService();
                CreatedStop = service.AddStop(NameBox.Text.Trim(), AddressBox.Text.Trim());
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}