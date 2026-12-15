using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class OrderManagementPage : Page
    {
        private readonly MainWindow _mainWindow;

        private List<Orders> _allOrders =
            new List<Orders>();

        public OrderManagementPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            LoadOrders();
        }

        // Загрузка заказов

        private void LoadOrders()
        {
            try
            {
                _allOrders = Core.Context.Orders
                    .AsNoTracking()
                    .OrderByDescending(x => x.CreatedAt)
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
            if (OrdersDataGrid == null ||
                SearchTextBox == null ||
                FilterComboBox == null ||
                MessageTextBlock == null)
            {
                return;
            }

            string search =
                SearchTextBox.Text.Trim().ToLower();

            var result = _allOrders.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                result = result.Where(x =>
                    (x.OrderNumber ?? "")
                    .ToLower().Contains(search) ||

                    (x.DeliveryAddress ?? "")
                    .ToLower().Contains(search));
            }

            if (FilterComboBox.SelectedIndex > 0)
            {
                var item =
                    FilterComboBox.SelectedItem as ComboBoxItem;

                if (item != null)
                {
                    string status = item.Content.ToString();

                    result = result.Where(x =>
                        x.Status == status);
                }
            }

            var orders = result.ToList();

            OrdersDataGrid.ItemsSource = orders;

            MessageTextBlock.Text =
                "Найдено заказов: " + orders.Count;
        }

        private void SearchTextBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void FilterComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ResetButton_Click(
            object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();

            FilterComboBox.SelectedIndex = 0;

            ApplyFilters();
        }

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        // Выбор заказа

        private void OrdersDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (ActionsPanel == null)
                return;

            var order =
                OrdersDataGrid.SelectedItem as Orders;

            ClearOrderInfo();

            if (order == null)
                return;

            try
            {
                SelectedOrderTextBlock.Text =
                    "Заказ № " + order.OrderNumber;

                var user = Core.Context.Users
                    .AsNoTracking()
                    .FirstOrDefault(x =>
                        x.UserId == order.UserId);

                CustomerTextBlock.Text =
                    "Покупатель: " +
                    (user != null
                        ? user.Fio
                        : "Не найден");

                AddressTextBlock.Text =
                    "Адрес доставки: " +
                    order.DeliveryAddress;

                TotalTextBlock.Text =
                    $"Итого: {order.TotalAmount:N2} ₽";

                // Получение состава заказа

                var items =
                    (from item in Core.Context.OrderItems
                     join product in Core.Context.Products
                     on item.ProductId equals product.ProductId

                     where item.OrderId == order.OrderId

                     select new
                     {
                         ProductName = product.Name,

                         Quantity = item.Quantity,

                         UnitPrice = item.UnitPrice,

                         Total =
                             item.Quantity * item.UnitPrice
                     })
                    .ToList();

                OrderItemsDataGrid.ItemsSource = items;

                // Выбор текущего статуса

                foreach (ComboBoxItem item
                         in StatusComboBox.Items)
                {
                    if (item.Content.ToString() == order.Status)
                    {
                        StatusComboBox.SelectedItem = item;
                        break;
                    }
                }

                ActionsPanel.IsEnabled =
                    order.Status != "Выполнен" &&
                    order.Status != "Отменен";
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Проверка перехода между статусами

        private bool CanChangeStatus(
            string oldStatus, string newStatus)
        {
            if (oldStatus == "Новый")
            {
                return newStatus == "Собирается" ||
                       newStatus == "Отменен";
            }

            if (oldStatus == "Собирается")
            {
                return newStatus == "Доставляется" ||
                       newStatus == "Отменен";
            }

            if (oldStatus == "Доставляется")
            {
                return newStatus == "Выполнен" ||
                       newStatus == "Отменен";
            }

            return false;
        }

        // Изменение статуса заказа

        private void ChangeStatusButton_Click(
            object sender, RoutedEventArgs e)
        {
            var selected =
                OrdersDataGrid.SelectedItem as Orders;

            if (selected == null)
            {
                ShowMessage("Выберите заказ.");
                return;
            }

            var statusItem =
                StatusComboBox.SelectedItem as ComboBoxItem;

            if (statusItem == null)
            {
                ShowMessage("Выберите новый статус.");
                return;
            }

            string newStatus =
                statusItem.Content.ToString();

            if (selected.Status == newStatus)
            {
                ShowMessage(
                    "У заказа уже установлен этот статус.");

                return;
            }

            if (!CanChangeStatus(selected.Status, newStatus))
            {
                ShowMessage(
                    "Нельзя перевести заказ в выбранный статус.");

                return;
            }

            string message =
                "Изменить статус заказа № " +
                selected.OrderNumber +
                " на «" + newStatus + "»?";

            if (newStatus == "Отменен")
            {
                message +=
                    "\n\nТовары будут возвращены на склад.";
            }

            if (!DialogWindow.Confirm(
                message,
                "Изменение статуса"))
            {
                return;
            }

            var changedEntities = new List<object>();

            try
            {
                // Транзакция для изменения заказа
                // и восстановления остатков

                using (var transaction =
                    Core.Context.Database.BeginTransaction(
                        IsolationLevel.Serializable))
                {
                    var order = Core.Context.Orders
                        .FirstOrDefault(x =>
                            x.OrderId == selected.OrderId);

                    if (order == null)
                    {
                        throw new InvalidOperationException(
                            "Заказ не найден.");
                    }

                    Core.Context.Entry(order).Reload();

                    if (Core.Context.Entry(order).State ==
                        EntityState.Detached)
                    {
                        throw new InvalidOperationException(
                            "Заказ не найден.");
                    }

                    if (!CanChangeStatus(
                        order.Status, newStatus))
                    {
                        throw new InvalidOperationException(
                            "Статус заказа уже изменился.");
                    }

                    // Возвращение товаров на склад

                    if (newStatus == "Отменен")
                    {
                        var items = Core.Context.OrderItems
                            .AsNoTracking()
                            .Where(x =>
                                x.OrderId == order.OrderId)
                            .ToList();

                        foreach (var group in
                            items.GroupBy(x => x.ProductId))
                        {
                            var product =
                                Core.Context.Products
                                .FirstOrDefault(x =>
                                    x.ProductId == group.Key);

                            if (product == null)
                            {
                                throw new InvalidOperationException(
                                    "Товар не найден.");
                            }

                            Core.Context.Entry(product).Reload();

                            if (Core.Context.Entry(product).State ==
                                EntityState.Detached)
                            {
                                throw new InvalidOperationException(
                                    "Товар не найден.");
                            }

                            changedEntities.Add(product);

                            product.StockQuantity = checked(
                                product.StockQuantity +
                                group.Sum(x => x.Quantity));
                        }
                    }

                    changedEntities.Add(order);

                    order.Status = newStatus;

                    Core.Context.SaveChanges();

                    transaction.Commit();
                }
            }
            catch (Exception ex)
            {
                // Сброс изменений после неудачной операции

                foreach (var entity in changedEntities)
                {
                    Core.Context.Entry(entity).State =
                        EntityState.Detached;
                }

                ShowDatabaseError(ex);

                LoadOrders();

                return;
            }

            LoadOrders();

            DialogWindow.ShowMessage(
                newStatus == "Отменен"
                    ? "Заказ отменён. Товары возвращены на склад."
                    : "Статус заказа успешно изменён.",
                "Управление заказами");
        }

        // Очистка информации

        private void ClearOrderInfo()
        {
            SelectedOrderTextBlock.Text =
                "Выберите заказ в таблице";

            CustomerTextBlock.Text = "";

            AddressTextBlock.Text = "";

            TotalTextBlock.Text = "";

            OrderItemsDataGrid.ItemsSource = null;

            StatusComboBox.SelectedIndex = -1;

            ActionsPanel.IsEnabled = false;
        }

        // Предупреждения

        private void ShowMessage(string message)
        {
            DialogWindow.ShowMessage(
                message,
                "Предупреждение",
                MessageBoxImage.Warning);
        }

        // Ошибки

        private void ShowDatabaseError(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            DialogWindow.ShowMessage(
                "Не удалось выполнить операцию. " +
                "Обновите данные и попробуйте снова.",
                "Ошибка",
                MessageBoxImage.Error);
        }
    }
}