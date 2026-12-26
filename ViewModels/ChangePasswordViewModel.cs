using BusStationWPF.Infrastructure;
using BusStationWPF.Services;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class ChangePasswordViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly PasswordBox _oldBox;
        private readonly PasswordBox _newBox;

        public string Login { get; set; } = string.Empty;
        public ICommand ChangeCommand { get; }
        public ICommand BackCommand { get; }

        public ChangePasswordViewModel(IBusStationService service, PasswordBox oldBox, PasswordBox newBox)
        {
            _service = service;
            _oldBox = oldBox;
            _newBox = newBox;
            ChangeCommand = new RelayCommand(DoChange);
            BackCommand = new RelayCommand(DoBack);
        }

        private void DoChange(object? obj)
        {
            try
            {
                var user = _service.Authenticate(Login, _oldBox.Password);
                if (user == null) { MessageBox.Show("Неверный логин или старый пароль"); return; }
                _service.ChangePassword(user.Id, _oldBox.Password, _newBox.Password);
                MessageBox.Show("Пароль успешно изменён");
                DoBack(null);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void DoBack(object? obj)
        {
            new LoginWindow().Show();
            Application.Current.Windows[0].Close();
        }
    }
}