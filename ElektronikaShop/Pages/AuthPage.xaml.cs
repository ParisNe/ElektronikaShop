using ElektronikaShop.Services;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class AuthPage : Page
    {
        private readonly MainWindow _mainWindow;
        private readonly CaptchaService _captchaService = new CaptchaService();

        private int _failedAttempts;

        public static int? CurrentUserId { get; private set; }

        public AuthPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            Loaded += (s, e) =>
            {
                CurrentUserId = null;

                _mainWindow.ClearUserInfo();

                PasswordBox.Clear();
                LoginTextBox.Focus();
            };
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            ErrorTextBlock.Text = "";

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                ErrorTextBlock.Text = "Введите логин и пароль.";
                return;
            }

            if (_failedAttempts >= 3 &&
                !_captchaService.Check(CaptchaTextBox.Text.Trim()))
            {
                ErrorTextBlock.Text = "Неверный проверочный код.";

                GenerateCaptcha();
                return;
            }

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    var user = db.Users.FirstOrDefault(u =>
                        u.Login == login &&
                        u.IsActive == true);

                    if (user == null ||
                        !PasswordHasher.Verify(password, user.PasswordHash))
                    {
                        ErrorTextBlock.Text = "Неверный логин или пароль.";

                        PasswordBox.Clear();

                        _failedAttempts++;

                        if (_failedAttempts >= 3)
                        {
                            CaptchaPanel.Visibility = Visibility.Visible;

                            GenerateCaptcha();
                        }

                        return;
                    }

                    if (user.Role != "Администратор" &&
                        user.Role != "Пользователь")
                    {
                        ErrorTextBlock.Text = "Неизвестная роль пользователя.";
                        return;
                    }

                    _failedAttempts = 0;

                    CaptchaPanel.Visibility = Visibility.Collapsed;

                    CaptchaTextBox.Clear();
                    PasswordBox.Clear();

                    // Сохраняем ID пользователя
                    CurrentUserId = user.UserId;

                    _mainWindow.SetUserInfo(user.Login, user.Role);

                    if (user.Role == "Администратор")
                    {
                        _mainWindow.OpenPage(
                            new AdminDashboardPage(_mainWindow),
                            "Панель администратора");
                    }
                    else
                    {
                        _mainWindow.OpenPage(
                            new CatalogPage(_mainWindow, user.UserId),
                            "Каталог товаров");
                    }
                }
            }
            catch (Exception ex)
            {
                CurrentUserId = null;

                _mainWindow.ClearUserInfo();

                System.Diagnostics.Debug.WriteLine(ex);

                DialogWindow.ShowMessage(
                    "Не удалось выполнить вход.",
                    "Ошибка",
                    MessageBoxImage.Error);
            }
        }

        private void GenerateCaptcha()
        {
            _captchaService.Generate();

            CaptchaCodeTextBlock.Text = _captchaService.CurrentCode;

            CaptchaTextBox.Clear();
        }

        private void RefreshCaptcha_Click(object sender, RoutedEventArgs e)
        {
            GenerateCaptcha();

            CaptchaTextBox.Focus();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            PasswordBox.Clear();

            _mainWindow.OpenPage(
                new RegisterPage(_mainWindow),
                "Регистрация");
        }
    }
}