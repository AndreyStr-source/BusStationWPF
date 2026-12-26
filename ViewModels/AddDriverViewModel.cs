using BusStationWPF.Infrastructure;
using BusStationWPF.Services;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BusStationWPF.ViewModels
{
    public class AddDriverViewModel : ViewModelBase
    {
        private readonly IBusStationService _service;
        private readonly PasswordBox _passwordBox;

        public string Login { get; set; } = string.Empty;
        public string PersonnelNumber { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public bool Saved { get; private set; }

        public AddDriverViewModel(IBusStationService service, PasswordBox passwordBox)
        {
            _service = service;
            _passwordBox = passwordBox;
            SaveCommand = new RelayCommand(DoSsave);
            CancelCommand = new RelayCommand(DoCancel);
        }

        private void DoSsave(object? obj)
        {
            if (string.IsNullOrWhiteSpace(Login) ||
                string.IsNullOrWhiteSpace(_passwordBox.Password) ||
                string.IsNullOrWhiteSpace(PersonnelNumber) ||
                string.IsNullOrWhiteSpace(Phone))
            {
                MessageBox.Show("Заполните все поля");
                return;
            }

            if (PersonnelNumber.Length > 50)
            {
                MessageBox.Show("Табельный номер слишком длинный (макс. 50)");
                return;
            }

            if (Phone.Length > 20)
            {
                MessageBox.Show("Телефон слишком длинный (макс. 20)");
                return;
            }

            if (Login.Length > 50)
            {
                MessageBox.Show("Логин слишком длинный (макс. 50)");
                return;
            }

            try
            {
                bool ok = _service.AddDriver(Login, _passwordBox.Password, PersonnelNumber, Phone);
                if (!ok)
                {
                    MessageBox.Show("Пользователь с таким логином или табельный номер уже существует");
                    return;
                }

                Saved = true;
                CloseWindow(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void DoCancel(object? obj)
        {
            CloseWindow(false);
        }

        private void CloseWindow(bool result)
        {
            foreach (Window w in Application.Current.Windows)
            {
                if (w is AddDriverWindow)
                {
                    w.DialogResult = result;
                    return;
                }
            }
        }
    }
}