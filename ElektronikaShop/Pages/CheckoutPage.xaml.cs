using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class CheckoutPage : Page
    {
        private readonly MainWindow _mainWindow;
        private readonly int _userId;

        private List<CartViewModel> _items =
            new List<CartViewModel>();

        private decimal _total;
        private bool _isProcessing;

        public CheckoutPage(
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
            LoadOrder();
        }

        // Получение данных корзины

        private List<CartViewModel> GetCartItems(
            DB_ElektronikaShopEntities context)
        {
            return
                (from cart in context.CartItems

                 join product in context.Products
                 on cart.ProductId equals product.ProductId

                 join category in context.Categories
                 on product.CategoryId equals category.CategoryId

                 where cart.UserId == _userId

                 select new CartViewModel
                 {
                     CartItemId = cart.CartItemId,

                     ProductId = product.ProductId,

                     ProductName = product.Name,

                     Price = product.Price,

                     Quantity = cart.Quantity,

                     StockQuantity = product.StockQuantity,

                     IsActive =
                         product.IsActive == true &&
                         category.IsActive == true
                 })
                .OrderBy(x => x.ProductName)
                .ToList();
        }

        // Загрузка данных покупателя и заказа

        private void LoadOrder()
        {
            ConfirmOrderButton.IsEnabled = false;

            MessageTextBlock.Text = "";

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
                        _items.Clear();

                        OrderItemsDataGrid.ItemsSource = null;

                        ShowWarning("Ваш аккаунт недоступен.");

                        _mainWindow.OpenPage(
                            new AuthPage(_mainWindow),
                            "Авторизация");

                        return;
                    }

                    FioTextBox.Text = user.Fio;

                    EmailTextBox.Text = user.Email;

                    PhoneTextBox.Text = user.Phone;

                    _items = GetCartItems(context);
                }

                OrderItemsDataGrid.ItemsSource = _items;

                _total = _items.Sum(x => x.Total);

                CountTextBlock.Text =
                    "Количество товаров: " +
                    _items.Sum(x => x.Quantity);

                TotalTextBlock.Text =
                    $"Итого: {_total:N2} ₽";

                if (_items.Count == 0)
                {
                    MessageTextBlock.Text =
                        "Корзина пуста.";

                    return;
                }

                if (_items.Any(x => !x.IsAvailable))
                {
                    MessageTextBlock.Text =
                        "Некоторые товары недоступны. " +
                        "Вернитесь в корзину.";

                    return;
                }

                ConfirmOrderButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                _items.Clear();

                OrderItemsDataGrid.ItemsSource = null;

                CountTextBlock.Text = "";
                TotalTextBlock.Text = "";

                ShowError(ex);
            }
        }

        // Подтверждение заказа

        private void ConfirmOrderButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_isProcessing)
                return;

            string address =
                AddressTextBox.Text.Trim();

            // Проверка адреса

            if (string.IsNullOrWhiteSpace(address))
            {
                ShowWarning(
                    "Введите адрес доставки.");

                return;
            }

            if (address.Length < 10 ||
                address.Length > 250)
            {
                ShowWarning(
                    "Введите полный адрес доставки " +
                    "длиной от 10 до 250 символов.");

                return;
            }

            if (_items.Count == 0)
            {
                ShowWarning("Корзина пуста.");

                return;
            }

            if (!DialogWindow.Confirm(
                $"Подтвердить заказ на сумму {_total:N2} ₽?\n\n" +
                "Адрес доставки:\n" + address,
                "Подтверждение заказа",
                "Оформить"))
            {
                return;
            }

            _isProcessing = true;

            ConfirmOrderButton.IsEnabled = false;

            string orderNumber = "";

            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    using (var transaction =
                        context.Database.BeginTransaction(
                            IsolationLevel.Serializable))
                    {
                        // Проверка аккаунта

                        bool userActive = context.Users.Any(x =>
                            x.UserId == _userId &&
                            x.IsActive == true &&
                            x.Role == "Пользователь");

                        if (!userActive)
                        {
                            throw new InvalidOperationException(
                                "Ваш аккаунт недоступен.");
                        }

                        // Актуальное содержимое корзины

                        var cartItems = context.CartItems
                            .Where(x => x.UserId == _userId)
                            .ToList();

                        if (cartItems.Count == 0)
                        {
                            throw new InvalidOperationException(
                                "Корзина пуста.");
                        }

                        var currentItems =
                            GetCartItems(context);

                        if (currentItems.Count != cartItems.Count ||
                            currentItems.Any(x => !x.IsAvailable))
                        {
                            throw new InvalidOperationException(
                                "Некоторые товары недоступны.");
                        }

                        decimal currentTotal =
                            currentItems.Sum(x => x.Total);

                        // Проверка изменений корзины и цен

                        bool cartChanged =
                            currentItems.Count != _items.Count ||
                            currentItems.Any(x =>
                                !_items.Any(old =>
                                    old.CartItemId == x.CartItemId &&
                                    old.ProductId == x.ProductId &&
                                    old.Quantity == x.Quantity &&
                                    old.Price == x.Price));

                        if (cartChanged ||
                            currentTotal != _total)
                        {
                            throw new InvalidOperationException(
                                "Содержимое корзины или цены изменились. " +
                                "Проверьте заказ повторно.");
                        }

                        // Формирование номера заказа

                        orderNumber =
                            "ORD-" +
                            Guid.NewGuid()
                                .ToString("N")
                                .Substring(0, 20)
                                .ToUpperInvariant();

                        // Создание заказа

                        var order = new Orders
                        {
                            UserId = _userId,

                            OrderNumber = orderNumber,

                            Status = "Новый",

                            DeliveryAddress = address,

                            TotalAmount = currentTotal,

                            CreatedAt = DateTime.Now
                        };

                        context.Orders.Add(order);

                        context.SaveChanges();

                        // Добавление состава заказа

                        foreach (var group in
                            currentItems.GroupBy(x => x.ProductId))
                        {
                            var product = context.Products
                                .FirstOrDefault(x =>
                                    x.ProductId == group.Key &&
                                    x.IsActive == true);

                            int quantity =
                                group.Sum(x => x.Quantity);

                            if (product == null ||
                                quantity <= 0 ||
                                product.StockQuantity < quantity)
                            {
                                throw new InvalidOperationException(
                                    "Недостаточно товара на складе.");
                            }

                            var orderItem = new OrderItems
                            {
                                OrderId = order.OrderId,

                                ProductId = product.ProductId,

                                Quantity = quantity,

                                UnitPrice = product.Price
                            };

                            context.OrderItems.Add(orderItem);

                            // Списание товара со склада

                            product.StockQuantity -= quantity;
                        }

                        // Очистка корзины

                        context.CartItems.RemoveRange(cartItems);

                        context.SaveChanges();

                        // Подтверждение транзакции

                        transaction.Commit();
                    }
                }
            }
            catch (InvalidOperationException ex)
            {
                ShowWarning(ex.Message);

                LoadOrder();

                return;
            }
            catch (Exception ex)
            {
                ShowError(ex);

                LoadOrder();

                return;
            }
            finally
            {
                _isProcessing = false;
            }

            // Заказ успешно оформлен

            DialogWindow.ShowMessage(
                "Ваш заказ успешно оформлен!\n\n" +
                "Номер заказа: " + orderNumber +
                $"\n\nСумма: {_total:N2} ₽",
                "Заказ оформлен",
                MessageBoxImage.Information);

            _items.Clear();

            _mainWindow.OpenPage(
                new OrdersPage(_mainWindow, _userId),
                "Мои заказы");
        }

        // Возвращение в корзину

        private void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_isProcessing)
                return;

            _mainWindow.OpenPage(
                new CartPage(_mainWindow, _userId),
                "Корзина");
        }

        // Предупреждения

        private void ShowWarning(string message)
        {
            DialogWindow.ShowMessage(
                message,
                "Предупреждение",
                MessageBoxImage.Warning);
        }

        // Обработка ошибок

        private void ShowError(Exception ex)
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