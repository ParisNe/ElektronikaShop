using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class AdminDashboardPage : Page
    {
        private readonly MainWindow _mainWindow;

        public AdminDashboardPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;
        }

        // Управление товарами

        private void ProductsButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new ProductManagementPage(_mainWindow),
                "Управление товарами");
        }

        // Управление категориями

        private void CategoriesButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new CategoryManagementPage(_mainWindow),
                "Управление категориями");
        }

        // Управление заказами

        private void OrdersButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new OrderManagementPage(_mainWindow),
                "Управление заказами");
        }

        // Управление пользователями

        private void UsersButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new UserManagementPage(_mainWindow),
                "Управление пользователями");
        }

        // Статистика

        private void StatisticsButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new StatisticsPage(_mainWindow),
                "Статистика магазина");
        }

        // Отчёты

        private void ReportsButton_Click(
            object sender, RoutedEventArgs e)
        {
            _mainWindow.OpenPage(
                new ReportsPage(_mainWindow),
                "Отчёты");
        }
    }
}