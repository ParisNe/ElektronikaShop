using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class OrdersPage : Page
    {
        private readonly MainWindow _mainWindow;
        private readonly int _userId;

        private List<Orders> _allOrders =
            new List<Orders>();

        private bool _isLoaded;

        public OrdersPage(
            MainWindow mainWindow, int userId)
        {
            InitializeComponent();

            _mainWindow = mainWindow;
            _userId = userId;
        }

        // Загрузка страницы

        private void Page_Loaded(
            object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        // Загрузка заказов пользователя

        private void LoadOrders()
        {
            _isLoaded = false;

            _allOrders.Clear();

            OrdersDataGrid.ItemsSource = null;

            ClearDetails();

            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    bool userActive = context.Users.Any(x =>
                        x.UserId == _userId &&
                        x.IsActive == true &&
                        x.Role == "Пользователь");

                    if (!userActive)
                    {
                        DialogWindow.ShowMessage(
                            "Ваш аккаунт недоступен.",
                            "Предупреждение",
                            MessageBoxImage.Warning);

                        _mainWindow.OpenPage(
                            new AuthPage(_mainWindow),
                            "Авторизация");

                        return;
                    }

                    _allOrders = context.Orders
                        .AsNoTracking()
                        .Where(x => x.UserId == _userId)
                        .OrderByDescending(x => x.CreatedAt)
                        .ToList();
                }

                _isLoaded = true;

                ApplyFilters();
            }
            catch (Exception ex)
            {
                OrdersCountTextBlock.Text =
                    "Не удалось загрузить заказы.";

                ShowError(ex);
            }
        }

        // Поиск и фильтрация

        private void ApplyFilters()
        {
            if (!_isLoaded)
                return;

            string search =
                SearchTextBox.Text.Trim().ToLower();

            IEnumerable<Orders> result = _allOrders;

            if (!string.IsNullOrWhiteSpace(search))
            {
                result = result.Where(x =>
                    (x.OrderNumber ?? "")
                    .ToLower()
                    .Contains(search));
            }

            if (StatusComboBox.SelectedIndex > 0)
            {
                var item =
                    StatusComboBox.SelectedItem as ComboBoxItem;

                if (item != null)
                {
                    string status = item.Content.ToString();

                    result = result.Where(x =>
                        x.Status == status);
                }
            }

            var orders = result.ToList();

            OrdersDataGrid.ItemsSource = orders;

            OrdersDataGrid.SelectedItem = null;

            OrdersCountTextBlock.Text =
                "Найдено заказов: " + orders.Count;

            EmptyTextBlock.Visibility =
                orders.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            ClearDetails();
        }

        // Поиск по номеру заказа

        private void SearchTextBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Фильтрация по статусу

        private void StatusComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Сброс фильтров

        private void ResetButton_Click(
            object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();

            StatusComboBox.SelectedIndex = 0;

            ApplyFilters();
        }

        // Выбор заказа

        private void OrdersDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded || OrderDetailsPanel == null)
                return;

            var selected =
                OrdersDataGrid.SelectedItem as Orders;

            if (selected == null)
            {
                ClearDetails();
                return;
            }

            LoadOrderDetails(selected.OrderId);
        }

        // Загрузка состава заказа

        private void LoadOrderDetails(int orderId)
        {
            ClearDetails();

            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    bool userActive = context.Users.Any(x =>
                        x.UserId == _userId &&
                        x.IsActive == true &&
                        x.Role == "Пользователь");

                    if (!userActive)
                    {
                        _allOrders.Clear();

                        OrdersDataGrid.ItemsSource = null;

                        DialogWindow.ShowMessage(
                            "Ваш аккаунт недоступен.",
                            "Предупреждение",
                            MessageBoxImage.Warning);

                        _mainWindow.OpenPage(
                            new AuthPage(_mainWindow),
                            "Авторизация");

                        return;
                    }

                    var order = context.Orders
                        .AsNoTracking()
                        .FirstOrDefault(x =>
                            x.OrderId == orderId &&
                            x.UserId == _userId);

                    if (order == null)
                    {
                        DialogWindow.ShowMessage(
                            "Заказ не найден.",
                            "Предупреждение",
                            MessageBoxImage.Warning);

                        return;
                    }

                    var items =
                        (from item in context.OrderItems

                         join product in context.Products
                         on item.ProductId equals product.ProductId

                         where item.OrderId == order.OrderId

                         select new UserOrderItemViewModel
                         {
                             ProductName = product.Name,

                             Quantity = item.Quantity,

                             UnitPrice = item.UnitPrice
                         })
                        .ToList();

                    SelectedOrderTextBlock.Text =
                        "Заказ № " + order.OrderNumber;

                    StatusTextBlock.Text =
                        "Статус: " + order.Status;

                    DateTextBlock.Text =
                        $"Дата оформления: {order.CreatedAt:dd.MM.yyyy HH:mm}";

                    AddressTextBlock.Text =
                        "Адрес доставки: " +
                        order.DeliveryAddress;

                    TotalTextBlock.Text =
                        $"Итого: {order.TotalAmount:N2} ₽";

                    OrderItemsDataGrid.ItemsSource = items;

                    OrderDetailsPanel.Visibility =
                        Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                ClearDetails();

                ShowError(ex);
            }
        }

        // Очистка информации о заказе

        private void ClearDetails()
        {
            SelectedOrderTextBlock.Text =
                "Выберите заказ в таблице";

            OrderDetailsPanel.Visibility =
                Visibility.Collapsed;

            OrderItemsDataGrid.ItemsSource = null;

            StatusTextBlock.Text = "";
            DateTextBlock.Text = "";
            AddressTextBlock.Text = "";
            TotalTextBlock.Text = "";
        }

        // Обновление заказов

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        // Возвращение в каталог

        private void CatalogButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new CatalogPage(_mainWindow, _userId),
                "Каталог товаров");
        }

        // Обработка ошибок

        private void ShowError(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            DialogWindow.ShowMessage(
                "Не удалось загрузить информацию о заказах. " +
                "Проверьте подключение к базе данных.",
                "Ошибка",
                MessageBoxImage.Error);
        }
    }

    // Модель отображения состава заказа

    public class UserOrderItemViewModel
    {
        public string ProductName { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal Total
        {
            get
            {
                return Quantity * UnitPrice;
            }
        }
    }
}