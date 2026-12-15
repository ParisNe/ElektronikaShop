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

        private readonly CaptchaService _captchaService =
            new CaptchaService();

        private int _failedAttempts = 0;

        public AuthPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            Loaded += (sender, e) => LoginTextBox.Focus();
        }

        // Авторизация

        private void LoginButton_Click(
            object sender, RoutedEventArgs e)
        {
            ErrorTextBlock.Text = "";

            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            // Проверка заполнения полей

            if (string.IsNullOrWhiteSpace(login))
            {
                ErrorTextBlock.Text = "Введите логин.";

                LoginTextBox.Focus();

                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ErrorTextBlock.Text = "Введите пароль.";

                PasswordBox.Focus();

                return;
            }

            // Проверка капчи

            if (_failedAttempts >= 3)
            {
                if (!_captchaService.Check(
                    CaptchaTextBox.Text.Trim()))
                {
                    ErrorTextBlock.Text =
                        "Неверно введён проверочный код.";

                    GenerateCaptcha();

                    CaptchaTextBox.Focus();

                    return;
                }
            }

            try
            {
                // Поиск активного пользователя

                var user = Core.Context.Users
                    .FirstOrDefault(x =>
                        x.Login == login &&
                        x.IsActive == true);

                // Проверка пароля

                if (user == null ||
                    !PasswordHasher.Verify(
                        password,
                        user.PasswordHash))
                {
                    _failedAttempts++;

                    ErrorTextBlock.Text =
                        "Неверный логин или пароль.";

                    PasswordBox.Clear();

                    if (_failedAttempts >= 3)
                    {
                        CaptchaPanel.Visibility =
                            Visibility.Visible;

                        GenerateCaptcha();
                    }

                    PasswordBox.Focus();

                    return;
                }

                // Проверка роли

                if (user.Role != "Пользователь" &&
                    user.Role != "Администратор")
                {
                    DialogWindow.ShowMessage(
                        "Для вашей учётной записи указана неизвестная роль.",
                        "Ошибка авторизации",
                        MessageBoxImage.Warning);

                    return;
                }

                // Успешная авторизация

                _failedAttempts = 0;

                CaptchaPanel.Visibility =
                    Visibility.Collapsed;

                ErrorTextBlock.Text = "";

                PasswordBox.Clear();

                CaptchaTextBox.Clear();

                // Открытие каталога

                if (user.Role == "Пользователь")
                {
                    _mainWindow.OpenPage(
                        new CatalogPage(
                            _mainWindow,
                            user.UserId),
                        "Каталог товаров");

                    return;
                }

                // Открытие панели администратора

                if (user.Role == "Администратор")
                {
                    _mainWindow.OpenPage(
                        new AdminDashboardPage(_mainWindow),
                        "Панель администратора");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                DialogWindow.ShowMessage(
                    "Не удалось выполнить вход. " +
                    "Попробуйте ещё раз или проверьте подключение к базе данных.",
                    "Ошибка авторизации",
                    MessageBoxImage.Error);
            }
        }

        // Генерация нового проверочного кода

        private void GenerateCaptcha()
        {
            _captchaService.Generate();

            CaptchaCodeTextBlock.Text =
                _captchaService.CurrentCode;

            CaptchaTextBox.Clear();
        }

        // Обновление капчи

        private void RefreshCaptcha_Click(
            object sender, RoutedEventArgs e)
        {
            GenerateCaptcha();

            CaptchaTextBox.Focus();
        }

        // Переход к регистрации

        private void RegisterButton_Click(
            object sender, RoutedEventArgs e)
        {
            PasswordBox.Clear();

            _mainWindow.OpenPage(
                new RegisterPage(_mainWindow),
                "Регистрация");
        }
    }
}