using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class AdminDashboardPage : Page
    {
        private readonly MainWindow _mainWindow;

        // Минимальное количество товара на складе

        private const int LowStockLimit = 5;

        public AdminDashboardPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;
        }

        // Загрузка страницы

        private void Page_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            LoadStock();
        }

        // Загрузка складских остатков

        private void LoadStock()
        {
            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    // Получаем активные товары
                    // с остатком от 0 до 5 единиц

                    var products = db.Products
                        .AsNoTracking()
                        .Where(x =>
                            x.IsActive == true &&
                            x.Categories.IsActive == true &&
                            x.StockQuantity <= LowStockLimit)

                        .OrderBy(x => x.StockQuantity)
                        .ThenBy(x => x.Name)

                        .Select(x => new
                        {
                            x.ProductId,

                            x.Sku,

                            x.Name,

                            CategoryName = x.Categories.Name,

                            x.StockQuantity
                        })

                        .ToList();

                    // Товары, отсутствующие на складе

                    int outOfStock = products.Count(x =>
                        x.StockQuantity == 0);

                    // Товары, которые заканчиваются

                    int lowStock = products.Count(x =>
                        x.StockQuantity > 0 &&
                        x.StockQuantity <= LowStockLimit);

                    // Отображение количества

                    OutOfStockTextBlock.Text =
                        outOfStock.ToString();

                    LowStockTextBlock.Text =
                        lowStock.ToString();

                    // Заполнение таблицы

                    StockDataGrid.ItemsSource = products;

                    // Если товаров с низким остатком нет

                    if (products.Count == 0)
                    {
                        StockMessageTextBlock.Text =
                            "Нет товаров, требующих пополнения.";

                        StockMessageTextBlock.SetResourceReference(
                            TextBlock.ForegroundProperty,
                            "SuccessBrush");

                        StockExpander.Visibility =
                            Visibility.Collapsed;
                    }
                    else
                    {
                        StockMessageTextBlock.Text =
                            $"Требуют пополнения: {products.Count}. " +
                            $"Минимальный порог: {LowStockLimit} шт.";

                        StockMessageTextBlock.SetResourceReference(
                            TextBlock.ForegroundProperty,
                            "SecondaryTextBrush");

                        StockExpander.Visibility =
                            Visibility.Visible;

                        StockExpander.Header =
                            $"Товары, требующие пополнения ({products.Count})";
                    }

                    // Время последнего обновления

                    UpdatedTextBlock.Text =
                        "Последнее обновление: " +
                        DateTime.Now.ToString(
                            "dd.MM.yyyy HH:mm:ss");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                OutOfStockTextBlock.Text = "—";

                LowStockTextBlock.Text = "—";

                StockDataGrid.ItemsSource = null;

                StockExpander.Visibility =
                    Visibility.Collapsed;

                StockMessageTextBlock.Text =
                    "Не удалось загрузить складские остатки.";

                StockMessageTextBlock.SetResourceReference(
                    TextBlock.ForegroundProperty,
                    "DangerBrush");

                UpdatedTextBlock.Text = "";
            }
        }

        // Обновление складских остатков

        private void RefreshStockButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadStock();
        }

        // Управление товарами

        private void ProductsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new ProductManagementPage(_mainWindow),
                "Управление товарами");
        }

        // Управление категориями

        private void CategoriesButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new CategoryManagementPage(_mainWindow),
                "Управление категориями");
        }

        // Управление заказами

        private void OrdersButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new OrderManagementPage(_mainWindow),
                "Управление заказами");
        }

        // Управление пользователями

        private void UsersButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new UserManagementPage(_mainWindow),
                "Управление пользователями");
        }

        // Статистика

        private void StatisticsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new StatisticsPage(_mainWindow),
                "Статистика магазина");
        }

        // Отчёты

        private void ReportsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new ReportsPage(_mainWindow),
                "Отчёты");
        }
    }
}