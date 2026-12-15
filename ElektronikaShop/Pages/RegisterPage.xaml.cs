using ElektronikaShop.Services;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class RegisterPage : Page
    {
        private readonly MainWindow _mainWindow;

        public RegisterPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            Loaded += (sender, e) => FioTextBox.Focus();
        }

        // Регистрация пользователя

        private void RegisterButton_Click(
            object sender, RoutedEventArgs e)
        {
            MessageTextBlock.Text = "";

            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;
            string repeatPassword = RepeatPasswordBox.Password;

            string fio = FioTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();
            string phone = PhoneTextBox.Text.Trim();

            // Проверка заполнения полей

            if (string.IsNullOrWhiteSpace(fio))
            {
                ShowError("Введите ФИО.");
                FioTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                ShowError("Введите электронную почту.");
                EmailTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(phone))
            {
                ShowError("Введите номер телефона.");
                PhoneTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(login))
            {
                ShowError("Введите логин.");
                LoginTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Введите пароль.");
                PasswordBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(repeatPassword))
            {
                ShowError("Повторите пароль.");
                RepeatPasswordBox.Focus();
                return;
            }

            // Проверка электронной почты

            if (!Regex.IsMatch(
                email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ShowError("Введите корректную электронную почту.");
                EmailTextBox.Focus();
                return;
            }

            // Проверка номера телефона

            if (!Regex.IsMatch(
                phone,
                @"^\+?[0-9\s()-]+$"))
            {
                ShowError("Введите корректный номер телефона.");
                PhoneTextBox.Focus();
                return;
            }

            string phoneDigits = Regex.Replace(
                phone, @"\D", "");

            if (phoneDigits.Length < 10 ||
                phoneDigits.Length > 15)
            {
                ShowError("Номер телефона должен содержать от 10 до 15 цифр.");
                PhoneTextBox.Focus();
                return;
            }

            // Проверка логина

            if (login.Length < 4)
            {
                ShowError("Логин должен содержать минимум 4 символа.");
                LoginTextBox.Focus();
                return;
            }

            if (login.Any(char.IsWhiteSpace))
            {
                ShowError("Логин не должен содержать пробелы.");
                LoginTextBox.Focus();
                return;
            }

            // Проверка пароля

            if (password.Length < 8)
            {
                ShowError("Пароль должен содержать минимум 8 символов.");
                PasswordBox.Focus();
                return;
            }

            if (password != repeatPassword)
            {
                ShowError("Пароли не совпадают.");
                RepeatPasswordBox.Clear();
                RepeatPasswordBox.Focus();
                return;
            }

            Users user = null;

            try
            {
                // Проверка уникальности логина

                bool loginExists = Core.Context.Users
                    .Any(x => x.Login == login);

                if (loginExists)
                {
                    ShowError("Такой логин уже существует.");
                    LoginTextBox.Focus();
                    return;
                }

                // Проверка уникальности почты

                bool emailExists = Core.Context.Users
                    .Any(x => x.Email == email);

                if (emailExists)
                {
                    ShowError("Такая электронная почта уже используется.");
                    EmailTextBox.Focus();
                    return;
                }

                // Создание пользователя

                user = new Users
                {
                    Login = login,
                    PasswordHash = PasswordHasher.Hash(password),
                    Role = "Пользователь",
                    Fio = fio,
                    Email = email,
                    Phone = phone,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                Core.Context.Users.Add(user);

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                // Убираем несохранённого пользователя
                // из контекста Entity Framework

                if (user != null &&
                    Core.Context.Entry(user).State ==
                    System.Data.Entity.EntityState.Added)
                {
                    Core.Context.Entry(user).State =
                        System.Data.Entity.EntityState.Detached;
                }

                System.Diagnostics.Debug.WriteLine(ex);

                DialogWindow.ShowMessage(
                    "Не удалось создать аккаунт. " +
                    "Проверьте введённые данные и подключение к базе данных.",
                    "Ошибка регистрации",
                    MessageBoxImage.Error);

                return;
            }

            // Очистка паролей

            PasswordBox.Clear();
            RepeatPasswordBox.Clear();

            // Уведомление об успешной регистрации

            DialogWindow.ShowMessage(
                "Ваш аккаунт успешно создан. Теперь вы можете войти в приложение.",
                "Регистрация завершена",
                MessageBoxImage.Information);

            // Переход к авторизации

            _mainWindow.OpenPage(
                new AuthPage(_mainWindow),
                "Авторизация");
        }

        // Возвращение к авторизации

        private void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            PasswordBox.Clear();
            RepeatPasswordBox.Clear();

            _mainWindow.OpenPage(
                new AuthPage(_mainWindow),
                "Авторизация");
        }

        // Вывод ошибки под формой

        private void ShowError(string message)
        {
            MessageTextBlock.Text = message;
        }
    }
}