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
        private readonly MainWindow _window;

        private List<Orders> _orders = new List<Orders>();

        private Orders _selected;

        private bool _ready;

        public OrderManagementPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _window = mainWindow;
        }

        // Проверка прав администратора

        private bool Allowed(DB_ElektronikaShopEntities db)
        {
            int? id = AuthPage.CurrentUserId;

            return id.HasValue && db.Users.Any(u =>
                u.UserId == id.Value &&
                u.IsActive == true &&
                u.Role == "Администратор");
        }

        private void OnPageLoaded(
            object sender,
            RoutedEventArgs e)
        {
            LoadOrders();
        }

        // Загрузка всех заказов

        private void LoadOrders(int? selectId = null)
        {
            _ready = false;

            _selected = null;

            Details.Visibility = Visibility.Collapsed;

            OrdersDataGrid.ItemsSource = null;

            OrdersCountTextBlock.Text = "";
            MessageTextBlock.Text = "";

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    if (!Allowed(db))
                    {
                        _orders.Clear();

                        DialogWindow.ShowMessage(
                            "Войдите в аккаунт повторно.",
                            "Доступ ограничен");

                        _window.OpenPage(
                            new AuthPage(_window),
                            "Авторизация");

                        return;
                    }

                    _orders = db.Orders
                        .AsNoTracking()
                        .OrderByDescending(o => o.CreatedAt)
                        .ThenByDescending(o => o.OrderId)
                        .ToList();
                }

                _ready = true;

                Filter(selectId);
            }
            catch (Exception ex)
            {
                Error(ex, "Не удалось загрузить список заказов.");
            }
        }

        // Поиск и фильтрация

        private void Filter(int? selectId = null)
        {
            if (!_ready)
                return;

            _selected = null;

            Details.Visibility = Visibility.Collapsed;

            string search = SearchBox.Text.Trim();

            var item = StatusComboBox.SelectedItem as ComboBoxItem;

            string status = item == null
                ? ""
                : item.Content.ToString();

            var result = _orders.Where(o =>

                (StatusComboBox.SelectedIndex <= 0 ||
                 o.Status == status) &&

                ((o.OrderNumber ?? "").IndexOf(
                    search, StringComparison.OrdinalIgnoreCase) >= 0 ||

                 (o.DeliveryAddress ?? "").IndexOf(
                    search, StringComparison.OrdinalIgnoreCase) >= 0))

                .ToList();

            OrdersDataGrid.ItemsSource = result;

            OrdersCountTextBlock.Text =
                "Заказов в списке: " + result.Count;

            MessageTextBlock.Text = result.Count == 0
                ? "Заказы не найдены."
                : "Выберите заказ для просмотра информации.";

            OrdersDataGrid.SelectedItem =
                result.FirstOrDefault(o => o.OrderId == selectId);
        }

        private void SearchChanged(
            object sender,
            TextChangedEventArgs e)
        {
            Filter();
        }

        private void FilterChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            Filter();
        }

        private void RefreshButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void ResetButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            SearchBox.Clear();

            StatusComboBox.SelectedIndex = 0;

            Filter();
        }

        // Просмотр выбранного заказа

        private void SelectOrder(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (!_ready)
                return;

            _selected = null;

            Details.Visibility = Visibility.Collapsed;

            var row = OrdersDataGrid.SelectedItem as Orders;

            if (row == null)
                return;

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    if (!Allowed(db))
                    {
                        LoadOrders();
                        return;
                    }

                    var order = db.Orders
                        .AsNoTracking()
                        .FirstOrDefault(o => o.OrderId == row.OrderId);

                    if (order == null ||
                        order.Status != row.Status ||
                        order.TotalAmount != row.TotalAmount)
                    {
                        LoadOrders();

                        MessageTextBlock.Text =
                            "Данные изменились. Выберите заказ заново.";

                        return;
                    }

                    Lines.ItemsSource =
                        (from line in db.OrderItems

                         join product in db.Products
                         on line.ProductId equals product.ProductId

                         where line.OrderId == order.OrderId

                         select new
                         {
                             product.Name,
                             line.Quantity,
                             line.UnitPrice,

                             Total = line.Quantity * line.UnitPrice
                         }).ToList();

                    var userName = db.Users
                        .Where(u => u.UserId == order.UserId)
                        .Select(u => u.Fio)
                        .FirstOrDefault();

                    DetailsTitle.Text =
                        "Заказ " + order.OrderNumber +
                        " · " + order.Status;

                    Info.Text =
                        "Покупатель: " + userName +
                        "\nАдрес доставки: " + order.DeliveryAddress;

                    Amount.Text =
                        $"Итого: {order.TotalAmount:N2} ₽";

                    // Получаем доступные статусы

                    var options = Options(order.Status);

                    NextStatus.ItemsSource = options;

                    NextStatus.SelectedIndex = -1;

                    NextStatus.IsEnabled = options.Length > 0;
                    SaveStatus.IsEnabled = options.Length > 0;

                    if (order.Status == "Новый")
                    {
                        Hint.Text =
                            "Ожидается оплата покупателем. " +
                            "Доступна только отмена заказа.";
                    }
                    else if (options.Length == 0)
                    {
                        Hint.Text = "Обработка заказа завершена.";
                    }
                    else
                    {
                        Hint.Text = "Выберите следующий статус заказа.";
                    }

                    _selected = order;

                    Details.Visibility = Visibility.Visible;

                    Details.BringIntoView();
                }
            }
            catch (Exception ex)
            {
                Error(ex, "Не удалось получить состав заказа.");
            }
        }

        // Доступные варианты изменения статуса

        private string[] Options(string status)
        {
            switch (status)
            {
                case "Новый":

                    return new[]
                    {
                        "Отменен"
                    };

                case "Оплачен":

                    return new[]
                    {
                        "Собирается",
                        "Отменен"
                    };

                case "Собирается":

                    return new[]
                    {
                        "Доставляется",
                        "Отменен"
                    };

                case "Доставляется":

                    return new[]
                    {
                        "Выполнен",
                        "Отменен"
                    };

                default:

                    return new string[0];
            }
        }

        // Изменение статуса заказа

        private void ChangeStatus(
            object sender,
            RoutedEventArgs e)
        {
            var order = _selected;

            string next = NextStatus.SelectedItem as string;

            if (order == null ||
                !Options(order.Status).Contains(next))
            {
                DialogWindow.ShowMessage(
                    "Выберите следующий статус.",
                    "Заказы");

                return;
            }

            string text =
                "Заказ " + order.OrderNumber +
                "\nУстановить статус «" + next + "»?";

            if (next == "Отменен")
            {
                text += "\nТовары будут возвращены на склад.";
            }

            if (!DialogWindow.Confirm(
                text,
                "Изменение статуса",
                "Подтвердить"))
            {
                return;
            }

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                using (var transaction = db.Database.BeginTransaction(
                    IsolationLevel.Serializable))
                {
                    if (!Allowed(db))
                    {
                        throw new ApplicationException(
                            "Доступ к операции закрыт.");
                    }

                    var currentOrder = db.Orders
                        .FirstOrDefault(o => o.OrderId == order.OrderId);

                    if (currentOrder == null ||
                        currentOrder.Status != order.Status ||
                        currentOrder.TotalAmount != order.TotalAmount ||
                        !Options(currentOrder.Status).Contains(next))
                    {
                        throw new ApplicationException(
                            "Заказ изменился. Проверьте его текущий статус.");
                    }

                    // Возвращение товаров на склад

                    if (next == "Отменен")
                    {
                        var items = db.OrderItems
                            .Where(i => i.OrderId == currentOrder.OrderId)
                            .OrderBy(i => i.ProductId)
                            .ToList();

                        foreach (var item in items)
                        {
                            var product = db.Products.Single(p =>
                                p.ProductId == item.ProductId);

                            product.StockQuantity = checked(
                                product.StockQuantity + item.Quantity);
                        }
                    }

                    currentOrder.Status = next;

                    db.SaveChanges();

                    transaction.Commit();
                }

                StatusComboBox.SelectedIndex = 0;

                LoadOrders(order.OrderId);

                DialogWindow.ShowMessage(
                    "Новый статус: " + next,
                    "Заказ " + order.OrderNumber);
            }
            catch (ApplicationException ex)
            {
                DialogWindow.ShowMessage(
                    ex.Message,
                    "Проверьте заказ",
                    MessageBoxImage.Warning);

                LoadOrders();
            }
            catch (Exception ex)
            {
                Error(ex, "Не удалось изменить статус заказа.");

                LoadOrders();
            }
        }

        private void Error(Exception ex, string text)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            DialogWindow.ShowMessage(
                text,
                "Ошибка",
                MessageBoxImage.Error);
        }
    }
}