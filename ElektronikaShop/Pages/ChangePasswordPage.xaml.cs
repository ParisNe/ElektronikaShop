using ElektronikaShop.Services;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class ChangePasswordPage : Page
    {
        private readonly MainWindow _mainWindow;
        private readonly int _userId;

        public ChangePasswordPage(
            MainWindow mainWindow, int userId)
        {
            InitializeComponent();

            _mainWindow = mainWindow;
            _userId = userId;
        }

        // Сохранение нового пароля

        private void SaveButton_Click(
            object sender, RoutedEventArgs e)
        {
            MessageTextBlock.Text = "";

            string oldPassword =
                OldPasswordBox.Password;

            string newPassword =
                NewPasswordBox.Password;

            string repeatPassword =
                RepeatPasswordBox.Password;

            // Проверка заполнения полей

            if (string.IsNullOrWhiteSpace(oldPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(repeatPassword))
            {
                ShowError("Заполните все поля.");

                return;
            }

            // Проверка длины пароля

            if (newPassword.Length < 8)
            {
                ShowError(
                    "Новый пароль должен содержать " +
                    "минимум 8 символов.");

                return;
            }

            // Проверка совпадения паролей

            if (newPassword != repeatPassword)
            {
                ShowError("Новые пароли не совпадают.");

                return;
            }

            // Проверка отличия нового пароля

            if (oldPassword == newPassword)
            {
                ShowError(
                    "Новый пароль должен отличаться от текущего.");

                return;
            }

            SaveButton.IsEnabled = false;

            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    var user = context.Users
                        .FirstOrDefault(x =>
                            x.UserId == _userId &&
                            x.IsActive == true &&
                            x.Role == "Пользователь");

                    if (user == null)
                    {
                        DialogWindow.ShowMessage(
                            "Ваш аккаунт недоступен.",
                            "Предупреждение",
                            MessageBoxImage.Warning);

                        ClearFields();

                        _mainWindow.OpenPage(
                            new AuthPage(_mainWindow),
                            "Авторизация");

                        return;
                    }

                    // Проверка текущего пароля

                    bool passwordCorrect =
                        PasswordHasher.Verify(
                            oldPassword,
                            user.PasswordHash);

                    if (!passwordCorrect)
                    {
                        ShowError(
                            "Неверно введён текущий пароль.");

                        OldPasswordBox.Clear();

                        OldPasswordBox.Focus();

                        return;
                    }

                    // Подтверждение изменения

                    if (!DialogWindow.Confirm(
                        "Вы действительно хотите изменить пароль?",
                        "Смена пароля",
                        "Сохранить"))
                    {
                        return;
                    }

                    // Хеширование нового пароля

                    user.PasswordHash =
                        PasswordHasher.Hash(newPassword);

                    // Сохранение в базе данных

                    context.SaveChanges();
                }

                ClearFields();

                DialogWindow.ShowMessage(
                    "Пароль успешно изменён.",
                    "Смена пароля",
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                DialogWindow.ShowMessage(
                    "Не удалось изменить пароль. " +
                    "Проверьте подключение к базе данных.",
                    "Ошибка",
                    MessageBoxImage.Error);
            }
            finally
            {
                SaveButton.IsEnabled = true;
            }
        }

        // Очистка полей

        private void ClearFields()
        {
            OldPasswordBox.Clear();

            NewPasswordBox.Clear();

            RepeatPasswordBox.Clear();

            MessageTextBlock.Text = "";
        }

        private void ClearButton_Click(
            object sender, RoutedEventArgs e)
        {
            ClearFields();
        }

        // Возвращение в каталог

        private void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            ClearFields();

            _mainWindow.OpenPage(
                new CatalogPage(_mainWindow, _userId),
                "Каталог товаров");
        }

        // Вывод сообщения об ошибке

        private void ShowError(string message)
        {
            MessageTextBlock.Text = message;
        }
    }
}