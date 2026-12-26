using BusStationWPF.Infrastructure;
using BusStationWPF.Services;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly PasswordBox _passwordBox;

        public string Login { get; set; } = string.Empty;
        public ICommand LoginCommand { get; }
        public ICommand RegisterCommand { get; }
        public ICommand ChangePasswordCommand { get; }

        public LoginViewModel(IBusStationService service, PasswordBox passwordBox)
        {
            _service = service;
            _passwordBox = passwordBox;
            LoginCommand = new RelayCommand(DoLogin);
            RegisterCommand = new RelayCommand(DoRegister);
            ChangePasswordCommand = new RelayCommand(DoChangePassword);
        }

        private void DoLogin(object? obj)
        {
            try
            {
                var user = _service.Authenticate(Login, _passwordBox.Password);
                if (user == null) { MessageBox.Show("Неверный логин или пароль"); return; }

                if (user.Role == "PASSENGER")
                {
                    int passengerId = _service.GetPassengerIdByUserId(user.Id);
                    new PassengerWindow(passengerId).Show();
                }
                else
                {
                    new MainWindow(user.Login, user.Role).Show();
                }
                Application.Current.Windows[0].Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void DoRegister(object? obj)
        {
            new RegisterWindow().Show();
            Application.Current.Windows[0].Close();
        }

        private void DoChangePassword(object? obj)
        {
            new ChangePasswordWindow().Show();
            Application.Current.Windows[0].Close();
        }
    }
}