using BusStationWPF.Infrastructure;
using BusStationWPF.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class RegisterViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly PasswordBox _passwordBox;

        public string FullName { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;

        public ICommand RegisterCommand { get; }
        public ICommand BackCommand { get; }

        public RegisterViewModel(IBusStationService service, PasswordBox passwordBox)
        {
            _service = service;
            _passwordBox = passwordBox;
            RegisterCommand = new RelayCommand(DoRegister);
            BackCommand = new RelayCommand(GoBack);
        }

        private void DoRegister(object? obj)
        {
            if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(_passwordBox.Password))
            {
                MessageBox.Show("Заполните все поля!");
                return;
            }

            bool success = _service.RegisterPassenger(Login, _passwordBox.Password, FullName);

            if (success)
            {
                MessageBox.Show("Регистрация успешна!");
                GoBack(null);
            }
            else
            {
                MessageBox.Show("Пользователь с таким логином уже существует!");
            }
        }

        private void GoBack(object? obj)
        {
            new LoginWindow().Show();
            Application.Current.Windows[0].Close();
        }
    }
}