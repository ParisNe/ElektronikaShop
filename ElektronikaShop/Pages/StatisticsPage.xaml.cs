using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class StatisticsPage : Page
    {
        private readonly MainWindow _mainWindow;

        private bool _isLoaded;

        public StatisticsPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;
        }

        // Загрузка страницы

        private void Page_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            _isLoaded = true;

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

        // Основная загрузка статистики

        private void LoadStatistics()
        {
            if (!_isLoaded)
                return;

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    DateTime? startDate = GetStartDate();

                    DateTime endDate =
                        DateTime.Today.AddDays(1);

                    // Получение заказов

                    IQueryable<Orders> orders = db.Orders
                        .AsNoTracking()
                        .Where(x => x.CreatedAt < endDate);

                    // Фильтрация по периоду

                    if (startDate.HasValue)
                    {
                        DateTime start = startDate.Value;

                        orders = orders.Where(x =>
                            x.CreatedAt >= start);

                        PeriodTextBlock.Text =
                            $"Период: {start:dd.MM.yyyy} — " +
                            $"{DateTime.Today:dd.MM.yyyy}";
                    }
                    else
                    {
                        PeriodTextBlock.Text =
                            "Период: за всё время";
                    }

                    // Активные пользователи

                    int usersCount = db.Users.Count(x =>
                        x.IsActive == true);

                    // Активные товары

                    int productsCount = db.Products.Count(x =>
                        x.IsActive == true);

                    // Общее количество заказов

                    int ordersCount = orders.Count();

                    // Выполненные заказы

                    var completedOrders = orders.Where(x =>
                        x.Status == "Выполнен");

                    int completedCount =
                        completedOrders.Count();

                    // Отменённые заказы

                    int cancelledCount = orders.Count(x =>
                        x.Status == "Отменен");

                    // Заказы в обработке

                    int processingCount =
                        ordersCount -
                        completedCount -
                        cancelledCount;

                    // Общая выручка

                    decimal revenue = completedOrders
                        .Sum(x => (decimal?)x.TotalAmount) ?? 0;

                    // Средний чек

                    decimal averageCheck = completedCount > 0
                        ? revenue / completedCount
                        : 0;

                    // Товары из выполненных заказов

                    var soldItems =
                        from item in db.OrderItems

                        join order in completedOrders
                        on item.OrderId equals order.OrderId

                        select item;

                    // Количество проданных товаров

                    int soldQuantity = soldItems
                        .Sum(x => (int?)x.Quantity) ?? 0;

                    // Карточки основных показателей

                    StatisticsCards.ItemsSource =
                        new List<StatisticsCardViewModel>
                        {
                            new StatisticsCardViewModel
                            {
                                Title = "Выручка",
                                Value = $"{revenue:N2} ₽"
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "Средний чек",
                                Value = $"{averageCheck:N2} ₽"
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "Продано товаров",
                                Value = $"{soldQuantity:N0} шт."
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "Всего заказов",
                                Value = ordersCount.ToString()
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "Выполненные заказы",
                                Value = completedCount.ToString()
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "Отменённые заказы",
                                Value = cancelledCount.ToString()
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "В обработке",
                                Value = processingCount.ToString()
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "Активные пользователи",
                                Value = usersCount.ToString()
                            },

                            new StatisticsCardViewModel
                            {
                                Title = "Активные товары",
                                Value = productsCount.ToString()
                            }
                        };

                    // График выручки

                    LoadRevenueChart(
                        completedOrders,
                        startDate,
                        revenue);

                    // Процентное распределение заказов

                    LoadOrderStatusChart(
                        ordersCount,
                        completedCount,
                        cancelledCount,
                        processingCount);

                    // Продажи по категориям

                    LoadCategoryStatistics(soldItems);

                    // Самые продаваемые товары

                    LoadTopProducts(soldItems);

                    // Последние заказы

                    LoadRecentOrders(orders);

                    UpdatedTextBlock.Text =
                        "Последнее обновление: " +
                        DateTime.Now.ToString(
                            "dd.MM.yyyy HH:mm:ss");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                ClearStatistics();

                UpdatedTextBlock.Text =
                    "Не удалось обновить статистику.";

                DialogWindow.ShowMessage(
                    "Не удалось загрузить статистику. " +
                    "Проверьте подключение к базе данных.",
                    "Ошибка",
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // ГРАФИК ВЫРУЧКИ
        // ==========================================

        private void LoadRevenueChart(
            IQueryable<Orders> completedOrders,
            DateTime? startDate,
            decimal revenue)
        {
            ChartRevenueTextBlock.Text =
                $"{revenue:N2} ₽";

            var chartData =
                new List<RevenueChartViewModel>();

            // Получение дат и сумм заказов

            var sales = completedOrders
                .Select(x => new
                {
                    x.CreatedAt,
                    x.TotalAmount
                })
                .ToList();

            // Проверка наличия данных

            if (sales.Count == 0)
            {
                RevenueChart.ItemsSource = null;

                EmptyChartTextBlock.Visibility =
                    Visibility.Visible;

                ChartScrollViewer.Visibility =
                    Visibility.Collapsed;

                ChartDescriptionTextBlock.Text =
                    "Выручка по выполненным заказам";

                return;
            }

            EmptyChartTextBlock.Visibility =
                Visibility.Collapsed;

            ChartScrollViewer.Visibility =
                Visibility.Visible;

            int selectedPeriod =
                PeriodComboBox.SelectedIndex;

            // Сегодня — группировка по часам

            if (selectedPeriod == 1)
            {
                ChartDescriptionTextBlock.Text =
                    "Выручка по часам за сегодняшний день";

                var hourlySales = sales
                    .GroupBy(x => x.CreatedAt.Hour)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => x.TotalAmount));

                for (int hour = 0;
                     hour <= DateTime.Now.Hour;
                     hour++)
                {
                    decimal amount;

                    hourlySales.TryGetValue(
                        hour, out amount);

                    chartData.Add(
                        new RevenueChartViewModel
                        {
                            Label = $"{hour:00}:00",

                            Amount = amount,

                            ToolTipText =
                                $"{hour:00}:00 — " +
                                $"{hour:00}:59\n" +
                                $"Выручка: {amount:N2} ₽"
                        });
                }
            }

            // Последние 7 или 30 дней

            else if (selectedPeriod == 2 ||
                     selectedPeriod == 3)
            {
                ChartDescriptionTextBlock.Text =
                    "Выручка по дням";

                var dailySales = sales
                    .GroupBy(x => x.CreatedAt.Date)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => x.TotalAmount));

                DateTime start = startDate.Value;

                for (DateTime date = start;
                     date <= DateTime.Today;
                     date = date.AddDays(1))
                {
                    decimal amount;

                    dailySales.TryGetValue(
                        date, out amount);

                    chartData.Add(
                        new RevenueChartViewModel
                        {
                            Label = date.ToString("dd.MM"),

                            Amount = amount,

                            ToolTipText =
                                $"{date:dd.MM.yyyy}\n" +
                                $"Выручка: {amount:N2} ₽"
                        });
                }
            }

            // Текущий год или всё время

            else
            {
                ChartDescriptionTextBlock.Text =
                    "Выручка по месяцам";

                var monthlySales = sales
                    .GroupBy(x => new DateTime(
                        x.CreatedAt.Year,
                        x.CreatedAt.Month,
                        1))
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => x.TotalAmount));

                DateTime firstMonth;

                if (selectedPeriod == 4)
                {
                    firstMonth = new DateTime(
                        DateTime.Today.Year, 1, 1);
                }
                else
                {
                    firstMonth = monthlySales.Keys.Min();
                }

                DateTime currentMonth = new DateTime(
                    DateTime.Today.Year,
                    DateTime.Today.Month,
                    1);

                for (DateTime month = firstMonth;
                     month <= currentMonth;
                     month = month.AddMonths(1))
                {
                    decimal amount;

                    monthlySales.TryGetValue(
                        month, out amount);

                    chartData.Add(
                        new RevenueChartViewModel
                        {
                            Label = month.ToString("MM.yyyy"),

                            Amount = amount,

                            ToolTipText =
                                $"{month:MMMM yyyy}\n" +
                                $"Выручка: {amount:N2} ₽"
                        });
                }
            }

            // Определение максимальной суммы

            decimal maxAmount = chartData.Count > 0
                ? chartData.Max(x => x.Amount)
                : 0;

            // Расчёт высоты столбцов

            foreach (var item in chartData)
            {
                if (maxAmount > 0)
                {
                    item.BarHeight =
                        (double)(item.Amount / maxAmount) * 180;
                }
                else
                {
                    item.BarHeight = 0;
                }

                item.AmountText =
                    FormatAmount(item.Amount);
            }

            RevenueChart.ItemsSource = chartData;

            ChartScrollViewer.ScrollToLeftEnd();
        }

        // Сокращённое отображение денежных сумм

        private string FormatAmount(decimal amount)
        {
            if (amount >= 1000000000)
            {
                return $"{amount / 1000000000:N1} млрд";
            }

            if (amount >= 1000000)
            {
                return $"{amount / 1000000:N1} млн";
            }

            if (amount >= 1000)
            {
                return $"{amount / 1000:N1} тыс.";
            }

            return $"{amount:N0}";
        }

        // ==========================================
        // ПРОЦЕНТНОЕ СООТНОШЕНИЕ ЗАКАЗОВ
        // ==========================================

        private void LoadOrderStatusChart(
            int total,
            int completed,
            int cancelled,
            int processing)
        {
            double completedPercent = total > 0
                ? completed * 100.0 / total
                : 0;

            double cancelledPercent = total > 0
                ? cancelled * 100.0 / total
                : 0;

            double processingPercent = total > 0
                ? processing * 100.0 / total
                : 0;

            // Выполненные

            CompletedProgressBar.Value =
                completedPercent;

            CompletedPercentTextBlock.Text =
                $"{completed} шт. ({completedPercent:F1}%)";

            // Отменённые

            CancelledProgressBar.Value =
                cancelledPercent;

            CancelledPercentTextBlock.Text =
                $"{cancelled} шт. ({cancelledPercent:F1}%)";

            // В обработке

            ProcessingProgressBar.Value =
                processingPercent;

            ProcessingPercentTextBlock.Text =
                $"{processing} шт. ({processingPercent:F1}%)";
        }

        // ==========================================
        // ПРОДАЖИ ПО КАТЕГОРИЯМ
        // ==========================================

        private void LoadCategoryStatistics(
            IQueryable<OrderItems> soldItems)
        {
            var categories = soldItems
                .GroupBy(x => new
                {
                    x.Products.CategoryId,

                    CategoryName =
                        x.Products.Categories.Name
                })

                .Select(g => new CategoryStatisticsViewModel
                {
                    CategoryName = g.Key.CategoryName,

                    Quantity = g.Sum(x => x.Quantity),

                    Amount = g.Sum(x =>
                        x.Quantity * x.UnitPrice)
                })

                .OrderByDescending(x => x.Amount)

                .ToList();

            // Существующая таблица категорий

            CategoriesDataGrid.ItemsSource = categories;

            // Общая сумма продаж товаров

            decimal totalAmount =
                categories.Sum(x => x.Amount);

            var chart =
                new List<HorizontalChartViewModel>();

            foreach (var category in categories)
            {
                double percent = totalAmount > 0
                    ? (double)(category.Amount /
                        totalAmount * 100)
                    : 0;

                chart.Add(new HorizontalChartViewModel
                {
                    Name = category.CategoryName,

                    Percent = percent,

                    ValueText =
                        $"{category.Amount:N2} ₽ " +
                        $"({percent:F1}%)"
                });
            }

            CategoryChart.ItemsSource = chart;

            EmptyCategoriesTextBlock.Visibility =
                chart.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        // ==========================================
        // ТОП-5 ПРОДАВАЕМЫХ ТОВАРОВ
        // ==========================================

        private void LoadTopProducts(
            IQueryable<OrderItems> soldItems)
        {
            var products = soldItems
                .GroupBy(x => new
                {
                    x.ProductId,

                    x.Products.Name
                })

                .Select(g => new
                {
                    Name = g.Key.Name,

                    Quantity = g.Sum(x => x.Quantity),

                    Amount = g.Sum(x =>
                        x.Quantity * x.UnitPrice)
                })

                .OrderByDescending(x => x.Quantity)

                .ThenByDescending(x => x.Amount)

                .ThenBy(x => x.Name)

                .Take(5)

                .ToList();

            var chart =
                new List<HorizontalChartViewModel>();

            int maxQuantity = products.Count > 0
                ? products.Max(x => x.Quantity)
                : 0;

            int position = 1;

            foreach (var product in products)
            {
                double percent = maxQuantity > 0
                    ? product.Quantity * 100.0 / maxQuantity
                    : 0;

                chart.Add(new HorizontalChartViewModel
                {
                    Name = position + ". " + product.Name,

                    Percent = percent,

                    ValueText =
                        $"{product.Quantity} шт. · " +
                        $"{product.Amount:N2} ₽"
                });

                position++;
            }

            TopProductsChart.ItemsSource = chart;

            EmptyProductsTextBlock.Visibility =
                chart.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        // ==========================================
        // ПОСЛЕДНИЕ ЗАКАЗЫ
        // ==========================================

        private void LoadRecentOrders(
            IQueryable<Orders> orders)
        {
            OrdersDataGrid.ItemsSource = orders
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.OrderId)
                .Take(10)
                .ToList();
        }

        // Очистка данных при ошибке

        private void ClearStatistics()
        {
            StatisticsCards.ItemsSource = null;

            RevenueChart.ItemsSource = null;

            CategoryChart.ItemsSource = null;

            TopProductsChart.ItemsSource = null;

            CategoriesDataGrid.ItemsSource = null;

            OrdersDataGrid.ItemsSource = null;

            ChartRevenueTextBlock.Text = "—";

            CompletedProgressBar.Value = 0;
            CancelledProgressBar.Value = 0;
            ProcessingProgressBar.Value = 0;

            CompletedPercentTextBlock.Text = "—";
            CancelledPercentTextBlock.Text = "—";
            ProcessingPercentTextBlock.Text = "—";

            EmptyChartTextBlock.Visibility =
                Visibility.Collapsed;

            EmptyCategoriesTextBlock.Visibility =
                Visibility.Collapsed;

            EmptyProductsTextBlock.Visibility =
                Visibility.Collapsed;
        }

        // Изменение периода

        private void PeriodComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (_isLoaded)
            {
                LoadStatistics();
            }
        }

        // Обновление статистики

        private void RefreshButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadStatistics();
        }
    }


    // Карточки основных показателей

    public class StatisticsCardViewModel
    {
        public string Title { get; set; }

        public string Value { get; set; }
    }

    // Столбчатый график выручки

    public class RevenueChartViewModel
    {
        public string Label { get; set; }

        public decimal Amount { get; set; }

        public double BarHeight { get; set; }

        public string AmountText { get; set; }

        public string ToolTipText { get; set; }
    }

    // Горизонтальные диаграммы

    public class HorizontalChartViewModel
    {
        public string Name { get; set; }

        public double Percent { get; set; }

        public string ValueText { get; set; }
    }

    // Статистика категорий

    public class CategoryStatisticsViewModel
    {
        public string CategoryName { get; set; }

        public int Quantity { get; set; }

        public decimal Amount { get; set; }
    }
}