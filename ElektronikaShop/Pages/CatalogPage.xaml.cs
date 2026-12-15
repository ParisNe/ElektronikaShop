using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace ElektronikaShop.Pages
{
    public partial class CatalogPage : Page
    {
        private readonly MainWindow _mainWindow;
        private readonly int _userId;

        private List<ProductViewModel> _allProducts =
            new List<ProductViewModel>();

        private bool _isLoaded;

        public CatalogPage(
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
            RefreshCatalog();
        }

        // Обновление каталога

        private void RefreshCatalog()
        {
            _isLoaded = false;

            try
            {
                LoadCategories();
                LoadProducts();
                UpdateCartCount();

                _isLoaded = true;

                ApplyFilters();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Загрузка категорий

        private void LoadCategories()
        {
            var selected =
                CategoryComboBox.SelectedItem as Categories;

            int selectedId = selected != null
                ? selected.CategoryId
                : 0;

            var categories = Core.Context.Categories
                .AsNoTracking()
                .Where(x => x.IsActive == true)
                .OrderBy(x => x.Name)
                .ToList();

            categories.Insert(0, new Categories
            {
                CategoryId = 0,
                Name = "Все категории"
            });

            CategoryComboBox.ItemsSource = categories;

            CategoryComboBox.SelectedItem =
                categories.FirstOrDefault(x =>
                    x.CategoryId == selectedId)
                ?? categories.First();
        }

        // Загрузка товаров

        private void LoadProducts()
        {
            _allProducts =
                (from product in Core.Context.Products

                 join category in Core.Context.Categories
                 on product.CategoryId equals category.CategoryId

                 where product.IsActive == true &&
                       category.IsActive == true

                 select new ProductViewModel
                 {
                     ProductId = product.ProductId,

                     CategoryId = category.CategoryId,

                     Name = product.Name,

                     Brand = product.Brand,

                     CategoryName = category.Name,

                     Description = product.Description,

                     ImagePath = product.ImagePath,

                     Price = product.Price,

                     StockQuantity = product.StockQuantity,

                     // Средняя оценка товара

                     AverageRating = product.Reviews
                         .Average(r => (double?)r.Rating) ?? 0,

                     // Количество отзывов

                     ReviewsCount = product.Reviews.Count()

                 })
                .OrderBy(x => x.Name)
                .ToList();

            foreach (var product in _allProducts)
            {
                product.ProductImage =
                    LoadImage(product.ImagePath);
            }
        }

        // Загрузка фотографии товара

        private BitmapImage LoadImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                var image = new BitmapImage();

                image.BeginInit();

                image.UriSource = new Uri(
                    path, UriKind.RelativeOrAbsolute);

                image.CacheOption =
                    BitmapCacheOption.OnLoad;

                image.DecodePixelWidth = 400;

                image.EndInit();

                image.Freeze();

                return image;
            }
            catch
            {
                return null;
            }
        }

        // Поиск, фильтрация и сортировка

        private void ApplyFilters()
        {
            if (!_isLoaded)
                return;

            string search =
                SearchTextBox.Text.Trim().ToLower();

            IEnumerable<ProductViewModel> result =
                _allProducts;

            // Поиск

            if (!string.IsNullOrWhiteSpace(search))
            {
                result = result.Where(x =>
                    (x.Name ?? "").ToLower()
                        .Contains(search) ||

                    (x.Brand ?? "").ToLower()
                        .Contains(search));
            }

            // Фильтрация по категории

            var category =
                CategoryComboBox.SelectedItem as Categories;

            if (category != null &&
                category.CategoryId != 0)
            {
                result = result.Where(x =>
                    x.CategoryId == category.CategoryId);
            }

            // Только товары в наличии

            if (InStockCheckBox.IsChecked == true)
            {
                result = result.Where(x =>
                    x.StockQuantity > 0);
            }

            // Сортировка

            switch (SortComboBox.SelectedIndex)
            {
                case 1:

                    result = result.OrderBy(x => x.Price);

                    break;

                case 2:

                    result = result.OrderByDescending(x => x.Price);

                    break;

                case 3:

                    result = result.OrderBy(x => x.Name);

                    break;

                case 4:

                    result = result
                        .OrderByDescending(x => x.AverageRating)
                        .ThenByDescending(x => x.ReviewsCount)
                        .ThenBy(x => x.Name);

                    break;
            }

            var products = result.ToList();

            ProductsItemsControl.ItemsSource = products;

            ProductsCountTextBlock.Text =
                "Найдено товаров: " + products.Count;

            EmptyTextBlock.Visibility =
                products.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        // Поиск

        private void SearchTextBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Изменение фильтров

        private void Filter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void StockFilter_Changed(
            object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        // Сброс фильтров

        private void ResetButton_Click(
            object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();

            CategoryComboBox.SelectedIndex = 0;

            SortComboBox.SelectedIndex = 0;

            InStockCheckBox.IsChecked = false;

            ApplyFilters();
        }

        // Обновление

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            RefreshCatalog();
        }

        // Подробная информация о товаре

        private void DetailsButton_Click(
            object sender, RoutedEventArgs e)
        {
            var button = sender as Button;

            var product = button != null
                ? button.Tag as ProductViewModel
                : null;

            if (product == null)
                return;

            string description =
                string.IsNullOrWhiteSpace(product.Description)
                    ? "Описание отсутствует."
                    : product.Description;

            string message =
                "Производитель: " + product.Brand +
                "\n\nКатегория: " + product.CategoryName +
                $"\n\nЦена: {product.Price:N2} ₽" +
                "\n\n" + product.StockText +
                "\n\nОписание:\n" + description;

            DialogWindow.ShowMessage(
                message,
                product.Name);
        }

        // Просмотр отзывов о товаре

        private void ReviewsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var button = sender as Button;

            var product = button?.Tag as ProductViewModel;

            if (product == null)
                return;

            var window = new ReviewsWindow(product.ProductId);

            window.Owner = _mainWindow;

            window.ShowDialog();

            // Обновление рейтинга после закрытия окна

            RefreshCatalog();
        }
        // Добавление товара в корзину

        private void AddToCartButton_Click(
            object sender, RoutedEventArgs e)
        {
            var button = sender as Button;

            var selected = button != null
                ? button.Tag as ProductViewModel
                : null;

            if (selected == null)
                return;

            try
            {
                // Проверяем актуальные данные в БД

                using (var context = new DB_ElektronikaShopEntities())
                {
                    using (var transaction =
                        context.Database.BeginTransaction(
                            IsolationLevel.Serializable))
                    {
                        bool userActive = context.Users.Any(x =>
                            x.UserId == _userId &&
                            x.IsActive == true &&
                            x.Role == "Пользователь");

                        if (!userActive)
                        {
                            ShowWarning(
                                "Ваш аккаунт недоступен.");

                            return;
                        }

                        var product = context.Products
                            .FirstOrDefault(x =>
                                x.ProductId == selected.ProductId &&
                                x.IsActive == true);

                        if (product == null)
                        {
                            ShowWarning(
                                "Товар больше недоступен.");

                            return;
                        }

                        bool categoryActive =
                            context.Categories.Any(x =>
                                x.CategoryId == product.CategoryId &&
                                x.IsActive == true);

                        if (!categoryActive)
                        {
                            ShowWarning(
                                "Категория товара недоступна.");

                            return;
                        }

                        if (product.StockQuantity <= 0)
                        {
                            ShowWarning(
                                "Товара нет в наличии.");

                            return;
                        }

                        var cartItem = context.CartItems
                            .FirstOrDefault(x =>
                                x.UserId == _userId &&
                                x.ProductId == product.ProductId);

                        int quantityInCart = cartItem != null
                            ? cartItem.Quantity
                            : 0;

                        if (quantityInCart >= product.StockQuantity)
                        {
                            ShowWarning(
                                "Нельзя добавить больше товаров, " +
                                "чем имеется на складе.");

                            return;
                        }

                        if (cartItem == null)
                        {
                            cartItem = new CartItems
                            {
                                UserId = _userId,

                                ProductId = product.ProductId,

                                Quantity = 1,

                                AddedAt = DateTime.Now
                            };

                            context.CartItems.Add(cartItem);
                        }
                        else
                        {
                            cartItem.Quantity++;
                        }

                        context.SaveChanges();

                        transaction.Commit();
                    }
                }

                UpdateCartCount();

                DialogWindow.ShowMessage(
                    "Товар добавлен в корзину.",
                    "Корзина");
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Количество товаров в корзине

        private void UpdateCartCount()
        {
            int count = Core.Context.CartItems
                .Where(x => x.UserId == _userId)
                .Sum(x => (int?)x.Quantity)
                ?? 0;

            CartButton.Content =
                "Корзина (" + count + ")";
        }

        // Переход в корзину

        private void CartButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new CartPage(_mainWindow, _userId),
                "Корзина");
        }

        // История заказов

        private void OrdersButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new OrdersPage(_mainWindow, _userId),
                "Мои заказы");
        }

        // Смена пароля

        private void ChangePasswordButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new ChangePasswordPage(
                    _mainWindow, _userId),
                "Смена пароля");
        }

        // Выход из аккаунта

        private void LogoutButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (!DialogWindow.Confirm(
                "Вы действительно хотите выйти из аккаунта?",
                "Выход из аккаунта",
                "Выйти"))
            {
                return;
            }

            _mainWindow.OpenPage(
                new AuthPage(_mainWindow),
                "Авторизация");
        }

        // Предупреждения

        private void ShowWarning(string message)
        {
            DialogWindow.ShowMessage(
                message,
                "Предупреждение",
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

    // Модель отображения товара

    public class ProductViewModel
    {
        public int ProductId { get; set; }

        public int CategoryId { get; set; }

        public string Name { get; set; }

        public string Brand { get; set; }

        public string CategoryName { get; set; }

        public string Description { get; set; }

        public string ImagePath { get; set; }

        public decimal Price { get; set; }

        public int StockQuantity { get; set; }

        public BitmapImage ProductImage { get; set; }

        // Средний рейтинг товара

        public double AverageRating { get; set; }

        // Количество отзывов

        public int ReviewsCount { get; set; }

        // Отображение рейтинга

        public string RatingText
        {
            get
            {
                if (ReviewsCount == 0)
                {
                    return "Нет отзывов";
                }

                return $"{AverageRating:F1} ({ReviewsCount})";
            }
        }

        public bool IsInStock
        {
            get
            {
                return StockQuantity > 0;
            }
        }

        public string StockText
        {
            get
            {
                return IsInStock
                    ? "В наличии: " + StockQuantity + " шт."
                    : "Нет в наличии";
            }
        }

        public Visibility PlaceholderVisibility
        {
            get
            {
                return ProductImage == null
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }
    }
}