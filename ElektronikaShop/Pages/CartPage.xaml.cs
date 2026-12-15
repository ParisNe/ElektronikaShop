using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class CartPage : Page
    {
        private readonly MainWindow _mainWindow;
        private readonly int _userId;

        private List<CartViewModel> _cartItems =
            new List<CartViewModel>();

        public CartPage(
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
            LoadCart();
        }

        // Проверка аккаунта

        private bool IsUserActive(
            DB_ElektronikaShopEntities context)
        {
            return context.Users.Any(x =>
                x.UserId == _userId &&
                x.IsActive == true &&
                x.Role == "Пользователь");
        }

        // Загрузка корзины

        private void LoadCart()
        {
            CheckoutButton.IsEnabled = false;
            ClearButton.IsEnabled = false;

            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    if (!IsUserActive(context))
                    {
                        CartDataGrid.ItemsSource = null;

                        _cartItems.Clear();

                        CountTextBlock.Text = "";
                        TotalTextBlock.Text = "";

                        ShowWarning("Ваш аккаунт недоступен.");

                        _mainWindow.OpenPage(
                            new AuthPage(_mainWindow),
                            "Авторизация");

                        return;
                    }

                    _cartItems =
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

                             StockQuantity =
                                 product.StockQuantity,

                             IsActive =
                                 product.IsActive == true &&
                                 category.IsActive == true
                         })
                        .OrderBy(x => x.ProductName)
                        .ToList();
                }

                CartDataGrid.ItemsSource = _cartItems;

                CartDataGrid.SelectedItem = null;

                UpdateTotals();
            }
            catch (Exception ex)
            {
                _cartItems.Clear();

                CartDataGrid.ItemsSource = null;

                CountTextBlock.Text = "";
                TotalTextBlock.Text = "";

                WarningTextBlock.Text =
                    "Не удалось загрузить корзину.";

                ShowError(ex);
            }
        }

        // Пересчёт итоговой стоимости

        private void UpdateTotals()
        {
            decimal total =
                _cartItems.Sum(x => x.Total);

            int count =
                _cartItems.Sum(x => x.Quantity);

            CountTextBlock.Text =
                "Количество товаров: " + count;

            TotalTextBlock.Text =
                $"Итого: {total:N2} ₽";

            bool hasItems =
                _cartItems.Count > 0;

            bool hasUnavailableItems =
                _cartItems.Any(x => !x.IsAvailable);

            EmptyTextBlock.Visibility =
                hasItems
                    ? Visibility.Collapsed
                    : Visibility.Visible;

            ClearButton.IsEnabled = hasItems;

            CheckoutButton.IsEnabled =
                hasItems && !hasUnavailableItems;

            WarningTextBlock.Text =
                hasUnavailableItems
                    ? "В корзине есть недоступные товары. " +
                      "Удалите их или измените количество."
                    : "";
        }

        // Выбор товара

        private void CartDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (ActionsPanel == null)
                return;

            var selected =
                CartDataGrid.SelectedItem as CartViewModel;

            ActionsPanel.IsEnabled = selected != null;

            if (selected == null)
            {
                SelectedProductTextBlock.Text =
                    "Выберите товар в таблице";

                QuantityTextBox.Clear();

                return;
            }

            SelectedProductTextBlock.Text =
                selected.ProductName;

            QuantityTextBox.Text =
                selected.Quantity.ToString();
        }

        // Увеличение количества

        private void IncreaseButton_Click(
            object sender, RoutedEventArgs e)
        {
            var selected =
                CartDataGrid.SelectedItem as CartViewModel;

            if (selected == null)
                return;

            if (selected.Quantity == int.MaxValue)
                return;

            ChangeQuantity(
                selected.CartItemId,
                selected.Quantity + 1);
        }

        // Уменьшение количества

        private void DecreaseButton_Click(
            object sender, RoutedEventArgs e)
        {
            var selected =
                CartDataGrid.SelectedItem as CartViewModel;

            if (selected == null)
                return;

            if (selected.Quantity <= 1)
            {
                ShowWarning(
                    "Минимальное количество — 1. " +
                    "Для удаления используйте кнопку «Удалить товар».");

                return;
            }

            ChangeQuantity(
                selected.CartItemId,
                selected.Quantity - 1);
        }

        // Сохранение введённого количества

        private void SaveQuantityButton_Click(
            object sender, RoutedEventArgs e)
        {
            var selected =
                CartDataGrid.SelectedItem as CartViewModel;

            if (selected == null)
            {
                ShowWarning("Выберите товар.");
                return;
            }

            int quantity;

            if (!int.TryParse(
                QuantityTextBox.Text, out quantity) ||
                quantity <= 0)
            {
                ShowWarning(
                    "Введите целое положительное количество.");

                return;
            }

            ChangeQuantity(
                selected.CartItemId, quantity);
        }

        // Изменение количества в базе данных

        private void ChangeQuantity(
            int cartItemId, int quantity)
        {
            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    using (var transaction =
                        context.Database.BeginTransaction(
                            IsolationLevel.Serializable))
                    {
                        if (!IsUserActive(context))
                        {
                            ShowWarning(
                                "Ваш аккаунт недоступен.");

                            return;
                        }

                        var cartItem = context.CartItems
                            .FirstOrDefault(x =>
                                x.CartItemId == cartItemId &&
                                x.UserId == _userId);

                        if (cartItem == null)
                        {
                            ShowWarning("Товар не найден.");
                            return;
                        }

                        var product = context.Products
                            .FirstOrDefault(x =>
                                x.ProductId ==
                                cartItem.ProductId);

                        if (product == null ||
                            product.IsActive != true)
                        {
                            ShowWarning(
                                "Товар больше недоступен.");

                            return;
                        }

                        bool categoryActive =
                            context.Categories.Any(x =>
                                x.CategoryId ==
                                product.CategoryId &&
                                x.IsActive == true);

                        if (!categoryActive)
                        {
                            ShowWarning(
                                "Категория товара недоступна.");

                            return;
                        }

                        if (quantity <= 0 ||
                            quantity > product.StockQuantity)
                        {
                            ShowWarning(
                                "Недостаточно товара на складе.\n" +
                                "Доступно: " +
                                product.StockQuantity + " шт.");

                            return;
                        }

                        cartItem.Quantity = quantity;

                        context.SaveChanges();

                        transaction.Commit();
                    }
                }

                LoadCart();

                // Сохраняем выделение товара

                CartDataGrid.SelectedItem =
                    _cartItems.FirstOrDefault(x =>
                        x.CartItemId == cartItemId);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Удаление товара

        private void DeleteButton_Click(
            object sender, RoutedEventArgs e)
        {
            var selected =
                CartDataGrid.SelectedItem as CartViewModel;

            if (selected == null)
            {
                ShowWarning("Выберите товар.");
                return;
            }

            if (!DialogWindow.Confirm(
                "Удалить товар «" +
                selected.ProductName + "» из корзины?",
                "Удаление товара",
                "Удалить"))
            {
                return;
            }

            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    if (!IsUserActive(context))
                    {
                        ShowWarning(
                            "Ваш аккаунт недоступен.");

                        return;
                    }

                    var cartItem = context.CartItems
                        .FirstOrDefault(x =>
                            x.CartItemId ==
                            selected.CartItemId &&
                            x.UserId == _userId);

                    if (cartItem != null)
                    {
                        context.CartItems.Remove(cartItem);

                        context.SaveChanges();
                    }
                }

                LoadCart();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Очистка корзины

        private void ClearButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_cartItems.Count == 0)
                return;

            if (!DialogWindow.Confirm(
                "Вы действительно хотите очистить корзину?",
                "Очистка корзины",
                "Очистить"))
            {
                return;
            }

            try
            {
                using (var context =
                    new DB_ElektronikaShopEntities())
                {
                    if (!IsUserActive(context))
                    {
                        ShowWarning(
                            "Ваш аккаунт недоступен.");

                        return;
                    }

                    var items = context.CartItems
                        .Where(x => x.UserId == _userId)
                        .ToList();

                    context.CartItems.RemoveRange(items);

                    context.SaveChanges();
                }

                LoadCart();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Обновление корзины

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadCart();
        }

        // Возвращение в каталог

        private void CatalogButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (NavigationService != null &&
                NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
            else
            {
                _mainWindow.OpenPage(
                    new CatalogPage(_mainWindow, _userId),
                    "Каталог товаров");
            }
        }

        // Переход к оформлению заказа

        private void CheckoutButton_Click(
            object sender, RoutedEventArgs e)
        {
            // Повторная проверка актуальных остатков

            LoadCart();

            if (_cartItems.Count == 0)
            {
                ShowWarning("Корзина пуста.");
                return;
            }

            if (_cartItems.Any(x => !x.IsAvailable))
            {
                ShowWarning(
                    "Некоторые товары недоступны. " +
                    "Проверьте содержимое корзины.");

                return;
            }

            _mainWindow.OpenPage(
                new CheckoutPage(_mainWindow, _userId),
                "Оформление заказа");
        }

        // Предупреждения

        private void ShowWarning(string message)
        {
            DialogWindow.ShowMessage(
                message,
                "Корзина",
                MessageBoxImage.Warning);
        }

        // Ошибки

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

    // Модель отображения корзины

    public class CartViewModel
    {
        public int CartItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public int StockQuantity { get; set; }

        public bool IsActive { get; set; }

        public decimal Total
        {
            get
            {
                return Price * Quantity;
            }
        }

        public bool IsAvailable
        {
            get
            {
                return IsActive &&
                       Quantity > 0 &&
                       Quantity <= StockQuantity;
            }
        }

        public string Status
        {
            get
            {
                if (!IsActive)
                    return "Недоступен";

                if (StockQuantity == 0)
                    return "Нет в наличии";

                if (Quantity <= 0)
                    return "Некорректное количество";

                if (Quantity > StockQuantity)
                    return "Недостаточно товара";

                return "В наличии";
            }
        }
    }
}