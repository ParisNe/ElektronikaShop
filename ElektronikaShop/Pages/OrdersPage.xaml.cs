using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class OrdersPage : Page
    {
        private readonly MainWindow _window;
        private readonly int _userId;

        private List<Orders> _orders = new List<Orders>();

        private Orders _selected;

        private bool _ready;

        public OrdersPage(MainWindow mainWindow, int userId)
        {
            InitializeComponent();

            _window = mainWindow;
            _userId = userId;
        }

        // Проверка доступа пользователя

        private bool Allowed(DB_ElektronikaShopEntities db)
        {
            return AuthPage.CurrentUserId == _userId &&
                   db.Users.Any(u =>
                       u.UserId == _userId &&
                       u.IsActive == true &&
                       u.Role == "Пользователь");
        }

        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        // Загрузка заказов пользователя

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
                        .Where(o => o.UserId == _userId)
                        .OrderByDescending(o => o.CreatedAt)
                        .ThenByDescending(o => o.OrderId)
                        .ToList();
                }

                _ready = true;

                Filter(selectId);
            }
            catch (Exception ex)
            {
                Error(ex, "Не удалось загрузить заказы.");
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
                : "Выберите заказ, чтобы посмотреть его состав.";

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

        // Просмотр состава заказа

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
                        .FirstOrDefault(o =>
                            o.OrderId == row.OrderId &&
                            o.UserId == _userId);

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

                    DetailsTitle.Text =
                        "Заказ " + order.OrderNumber +
                        " · " + order.Status;

                    Info.Text =
                        "Адрес доставки: " + order.DeliveryAddress;

                    Amount.Text =
                        $"Итого: {order.TotalAmount:N2} ₽";

                    // Оплачивать можно только новые заказы

                    bool canPay = order.Status == "Новый";

                    PayButton.Visibility = canPay
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                    Hint.Text = canPay
                        ? "Учебная оплата. Деньги не списываются."
                        : "";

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

        // Оплата заказа

        private void Pay(object sender, RoutedEventArgs e)
        {
            var order = _selected;

            if (order == null || order.Status != "Новый")
                return;

            string text =
                $"Заказ {order.OrderNumber}\n" +
                $"Сумма к оплате: {order.TotalAmount:N2} ₽\n\n" +
                "Подтвердить тестовую оплату?\n" +
                "Деньги не списываются.";

            if (!DialogWindow.Confirm(
                text,
                "Тестовая оплата",
                "Оплатить"))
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

                    var currentOrder = db.Orders.FirstOrDefault(o =>
                        o.OrderId == order.OrderId &&
                        o.UserId == _userId);

                    if (currentOrder == null ||
                        currentOrder.Status != "Новый" ||
                        currentOrder.TotalAmount != order.TotalAmount)
                    {
                        throw new ApplicationException(
                            "Заказ изменился или уже был оплачен.");
                    }

                    currentOrder.Status = "Оплачен";

                    db.SaveChanges();

                    transaction.Commit();
                }

                StatusComboBox.SelectedIndex = 0;

                LoadOrders(order.OrderId);

                DialogWindow.ShowMessage(
                    "Тестовая оплата прошла успешно.\n" +
                    "Деньги не списывались.",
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
                Error(ex, "Не удалось выполнить оплату.");

                LoadOrders();
            }
        }

        // Возвращение в каталог

        private void Catalog(object sender, RoutedEventArgs e)
        {
            _window.OpenPage(
                new CatalogPage(_window, _userId),
                "Каталог товаров");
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