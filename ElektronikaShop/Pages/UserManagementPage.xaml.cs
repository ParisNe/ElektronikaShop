using ElektronikaShop.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class UserManagementPage : Page
    {
        private readonly MainWindow _mainWindow;

        private List<Users> _allUsers =
            new List<Users>();

        public UserManagementPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            LoadUsers();
        }

        // Загрузка пользователей

        private void LoadUsers()
        {
            try
            {
                _allUsers = Core.Context.Users
                    .AsNoTracking()
                    .OrderBy(x => x.Login)
                    .ToList();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Поиск и фильтрация

        private void ApplyFilters()
        {
            if (UsersDataGrid == null ||
                SearchTextBox == null ||
                RoleFilterComboBox == null ||
                StatusFilterComboBox == null)
            {
                return;
            }

            string search =
                SearchTextBox.Text.Trim().ToLower();

            var result = _allUsers.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                result = result.Where(x =>
                    (x.Login ?? "").ToLower().Contains(search) ||
                    (x.Fio ?? "").ToLower().Contains(search) ||
                    (x.Email ?? "").ToLower().Contains(search));
            }

            if (RoleFilterComboBox.SelectedIndex == 1)
            {
                result = result.Where(x =>
                    x.Role == "Пользователь");
            }

            if (RoleFilterComboBox.SelectedIndex == 2)
            {
                result = result.Where(x =>
                    x.Role == "Администратор");
            }

            if (StatusFilterComboBox.SelectedIndex == 1)
            {
                result = result.Where(x =>
                    x.IsActive == true);
            }

            if (StatusFilterComboBox.SelectedIndex == 2)
            {
                result = result.Where(x =>
                    x.IsActive == false);
            }

            var users = result.ToList();

            UsersDataGrid.ItemsSource = users;

            MessageTextBlock.Text =
                "Найдено пользователей: " + users.Count;
        }

        private void SearchTextBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void Filter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ResetButton_Click(
            object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();

            RoleFilterComboBox.SelectedIndex = 0;
            StatusFilterComboBox.SelectedIndex = 0;

            ApplyFilters();
        }

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        // Выбор пользователя

        private void UsersDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (ActionsPanel == null)
                return;

            var user =
                UsersDataGrid.SelectedItem as Users;

            NewPasswordBox.Clear();
            RepeatPasswordBox.Clear();

            ActionsPanel.IsEnabled = user != null;

            if (user == null)
            {
                SelectedUserTextBlock.Text =
                    "Выберите пользователя в таблице";

                NewRoleComboBox.SelectedIndex = -1;

                return;
            }

            SelectedUserTextBlock.Text =
                user.Fio + " (" + user.Login + ")";

            NewRoleComboBox.SelectedIndex =
                user.Role == "Администратор" ? 1 : 0;

            ChangeStatusButton.Content =
                user.IsActive == true
                    ? "Заблокировать"
                    : "Разблокировать";
        }

        // Получение пользователя из контекста

        private Users GetSelectedUser()
        {
            var selected =
                UsersDataGrid.SelectedItem as Users;

            if (selected == null)
            {
                ShowMessage("Выберите пользователя.");

                return null;
            }

            var user = Core.Context.Users
                .FirstOrDefault(x =>
                    x.UserId == selected.UserId);

            if (user != null)
            {
                Core.Context.Entry(user).Reload();
            }

            if (user == null ||
                Core.Context.Entry(user).State ==
                EntityState.Detached)
            {
                ShowMessage("Пользователь не найден.");

                return null;
            }

            return user;
        }

        // Блокировка и разблокировка

        private void ChangeStatusButton_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                var user = GetSelectedUser();

                if (user == null)
                    return;

                if (user.Role == "Администратор" &&
                    user.IsActive == true)
                {
                    ShowMessage(
                        "Нельзя заблокировать администратора.");

                    return;
                }

                string action = user.IsActive == true
                    ? "заблокировать"
                    : "разблокировать";

                if (!DialogWindow.Confirm(
                    "Вы действительно хотите " +
                    action + " пользователя «" +
                    user.Login + "»?",
                    "Изменение статуса"))
                {
                    return;
                }

                SaveUserChanges(user, () =>
                {
                    user.IsActive = !user.IsActive;
                });

                LoadUsers();

                DialogWindow.ShowMessage(
                    "Статус пользователя успешно изменён.",
                    "Управление пользователями");
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Изменение роли

        private void ChangeRoleButton_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                var user = GetSelectedUser();

                if (user == null)
                    return;

                var selectedRole =
                    NewRoleComboBox.SelectedItem as ComboBoxItem;

                if (selectedRole == null)
                {
                    ShowMessage("Выберите новую роль.");

                    return;
                }

                string newRole =
                    selectedRole.Content.ToString();

                if (user.Role == newRole)
                {
                    ShowMessage(
                        "У пользователя уже установлена эта роль.");

                    return;
                }

                // Защита существующих администраторов

                if (user.Role == "Администратор")
                {
                    ShowMessage(
                        "Изменение роли существующего администратора запрещено.");

                    return;
                }

                if (user.IsActive != true)
                {
                    ShowMessage(
                        "Сначала разблокируйте пользователя.");

                    return;
                }

                if (!DialogWindow.Confirm(
                    "Изменить роль пользователя «" +
                    user.Login + "» на «" +
                    newRole + "»?",
                    "Изменение роли"))
                {
                    return;
                }

                SaveUserChanges(user, () =>
                {
                    user.Role = newRole;
                });

                LoadUsers();

                DialogWindow.ShowMessage(
                    "Роль пользователя успешно изменена.",
                    "Изменение роли");
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Смена пароля

        private void ChangePasswordButton_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                var user = GetSelectedUser();

                if (user == null)
                    return;

                if (user.Role == "Администратор")
                {
                    ShowMessage(
                        "Сброс пароля администратора через эту страницу запрещён.");

                    return;
                }

                string password =
                    NewPasswordBox.Password;

                string repeatPassword =
                    RepeatPasswordBox.Password;

                if (string.IsNullOrWhiteSpace(password) ||
                    string.IsNullOrWhiteSpace(repeatPassword))
                {
                    ShowMessage("Заполните оба поля пароля.");

                    return;
                }

                if (password.Length < 8)
                {
                    ShowMessage(
                        "Пароль должен содержать минимум 8 символов.");

                    return;
                }

                if (password != repeatPassword)
                {
                    ShowMessage("Пароли не совпадают.");

                    return;
                }

                if (!DialogWindow.Confirm(
                    "Сменить пароль пользователя «" +
                    user.Login + "»?",
                    "Смена пароля"))
                {
                    return;
                }

                SaveUserChanges(user, () =>
                {
                    user.PasswordHash =
                        PasswordHasher.Hash(password);
                });

                NewPasswordBox.Clear();
                RepeatPasswordBox.Clear();

                DialogWindow.ShowMessage(
                    "Пароль пользователя успешно изменён.",
                    "Смена пароля");
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Сохранение изменений

        private void SaveUserChanges(
            Users user, Action change)
        {
            var entry = Core.Context.Entry(user);

            var oldValues = entry.CurrentValues.Clone();

            try
            {
                change();

                Core.Context.SaveChanges();
            }
            catch
            {
                entry.CurrentValues.SetValues(oldValues);

                entry.State = EntityState.Unchanged;

                throw;
            }
        }

        // Предупреждения

        private void ShowMessage(string message)
        {
            DialogWindow.ShowMessage(
                message,
                "Предупреждение",
                MessageBoxImage.Warning);
        }

        // Ошибки базы данных

        private void ShowDatabaseError(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            DialogWindow.ShowMessage(
                "Не удалось выполнить операцию. " +
                "Проверьте подключение к базе данных.",
                "Ошибка",
                MessageBoxImage.Error);
        }
    }
}