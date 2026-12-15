using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class StatisticsPage : Page
    {
        private readonly MainWindow _mainWindow;

        public StatisticsPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            LoadStatistics();
        }

        // Получение начальной даты периода

        private DateTime? GetStartDate()
        {
            switch (PeriodComboBox.SelectedIndex)
            {
                case 1:
                    return DateTime.Today;

                case 2:
                    return DateTime.Today.AddDays(-6);

                case 3:
                    return DateTime.Today.AddDays(-29);

                case 4:
                    return new DateTime(
                        DateTime.Today.Year, 1, 1);

                default:
                    return null;
            }
        }

        // Загрузка статистики

        private void LoadStatistics()
        {
            if (UpdatedTextBlock == null ||
                PeriodComboBox == null)
            {
                return;
            }

            try
            {
                DateTime? startDate = GetStartDate();

                IQueryable<Orders> orders = Core.Context.Orders
                    .AsNoTracking();

                // Фильтрация по периоду

                if (startDate.HasValue)
                {
                    DateTime start = startDate.Value;

                    DateTime end =
                        DateTime.Today.AddDays(1);

                    orders = orders.Where(x =>
                        x.CreatedAt >= start &&
                        x.CreatedAt < end);
                }

                // Активные пользователи

                UsersCountTextBlock.Text =
                    Core.Context.Users
                    .Count(x => x.IsActive == true)
                    .ToString();

                // Активные товары

                ProductsCountTextBlock.Text =
                    Core.Context.Products
                    .Count(x => x.IsActive == true)
                    .ToString();

                // Все заказы

                OrdersCountTextBlock.Text =
                    orders.Count().ToString();

                // Выполненные заказы

                var completedOrders = orders.Where(x =>
                    x.Status == "Выполнен");

                CompletedCountTextBlock.Text =
                    completedOrders.Count().ToString();

                // Отменённые заказы

                CancelledCountTextBlock.Text =
                    orders.Count(x =>
                        x.Status == "Отменен")
                    .ToString();

                // Выручка по выполненным заказам

                decimal revenue = completedOrders
                    .Sum(x => (decimal?)x.TotalAmount)
                    ?? 0;

                RevenueTextBlock.Text =
                    $"{revenue:N2} ₽";

                // Продажи по категориям

                LoadCategoryStatistics(completedOrders);

                // Последние заказы

                LoadRecentOrders(orders);

                UpdatedTextBlock.Text =
                    "Последнее обновление: " +
                    DateTime.Now.ToString(
                        "dd.MM.yyyy HH:mm:ss");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                UpdatedTextBlock.Text =
                    "Не удалось обновить статистику.";

                DialogWindow.ShowMessage(
                    "Не удалось загрузить статистику. " +
                    "Проверьте подключение к базе данных.",
                    "Ошибка",
                    MessageBoxImage.Error);
            }
        }

        // Статистика продаж по категориям

        private void LoadCategoryStatistics(
            IQueryable<Orders> completedOrders)
        {
            var categoryStatistics =
                (from item in Core.Context.OrderItems

                 join order in completedOrders
                 on item.OrderId equals order.OrderId

                 join product in Core.Context.Products
                 on item.ProductId equals product.ProductId

                 join category in Core.Context.Categories
                 on product.CategoryId equals category.CategoryId

                 group new
                 {
                     item.Quantity,

                     Total =
                         item.Quantity * item.UnitPrice
                 }

                 by new
                 {
                     category.CategoryId,
                     category.Name
                 }

                 into categoryGroup

                 select new CategoryStatisticsViewModel
                 {
                     CategoryName =
                         categoryGroup.Key.Name,

                     Quantity =
                         categoryGroup.Sum(x => x.Quantity),

                     Amount =
                         categoryGroup.Sum(x => x.Total)
                 })

                .OrderByDescending(x => x.Amount)
                .ToList();

            CategoriesDataGrid.ItemsSource =
                categoryStatistics;
        }

        // Последние 10 заказов

        private void LoadRecentOrders(
            IQueryable<Orders> orders)
        {
            OrdersDataGrid.ItemsSource = orders
                .OrderByDescending(x => x.CreatedAt)
                .Take(10)
                .ToList();
        }

        // Изменение периода

        private void PeriodComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            LoadStatistics();
        }

        // Обновление статистики

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadStatistics();
        }
    }

    // Модель отображения статистики категорий

    public class CategoryStatisticsViewModel
    {
        public string CategoryName { get; set; }

        public int Quantity { get; set; }

        public decimal Amount { get; set; }
    }
}