using ElektronikaShop.Pages;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace ElektronikaShop
{
    public partial class MainWindow : Window
    {
        private bool _isDarkTheme = false;

        private DispatcherTimer _timer;

        // Отображение информации о пользователе
        public void SetUserInfo(string login, string role)
        {
            UserNameTextBlock.Text = login;
            UserRoleTextBlock.Text = role;

            UserInfoPanel.Visibility = Visibility.Visible;
        }

        // Скрытие информации о пользователе
        public void ClearUserInfo()
        {
            UserNameTextBlock.Text = "";
            UserRoleTextBlock.Text = "";

            UserInfoPanel.Visibility = Visibility.Collapsed;
        }

        public MainWindow()
        {
            InitializeComponent();

            MainFrame.Navigate(new AuthPage(this));
        }

        // Загрузка главного окна

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            DateTimeNow.Text =
                DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");

            if (_timer != null)
                return;

            _timer = new DispatcherTimer();

            _timer.Interval = TimeSpan.FromSeconds(1);

            _timer.Tick += Timer_Tick;

            _timer.Start();
        }

        // Обновление даты и времени

        private void Timer_Tick(
            object sender, EventArgs e)
        {
            DateTimeNow.Text =
                DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
        }

        // Открытие страницы

        public void OpenPage(object page, string title)
        {
            Page currentPage = page as Page;

            if (currentPage != null)
            {
                currentPage.Title = title;
            }

            PageTitle.Text = title;

            MainFrame.Navigate(page);
        }

        // Обновление навигации

        private void MainFrame_Navigated(
    object sender, NavigationEventArgs e)
        {
            Page page = e.Content as Page;

            if (page is AuthPage)
            {
                ClearUserInfo();
                PageTitle.Text = "Авторизация";

                // Очищаем историю, только если она существует
                while (MainFrame.CanGoBack)
                {
                    MainFrame.RemoveBackEntry();
                }

                BackButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                if (page != null &&
                    !string.IsNullOrWhiteSpace(page.Title))
                {
                    PageTitle.Text = page.Title;
                }

                BackButton.Visibility = MainFrame.CanGoBack
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        // Возвращение на предыдущую страницу

        private void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        // Переключение темы

        private void ThemeButton_Click(
            object sender, RoutedEventArgs e)
        {
            bool newDarkTheme = !_isDarkTheme;

            string themeUri = newDarkTheme
                ? "/ElektronikaShop;component/Resources/DarkTheme.xaml"
                : "/ElektronikaShop;component/Resources/LightTheme.xaml";

            var newTheme = new ResourceDictionary
            {
                Source = new Uri(
                    themeUri,
                    UriKind.Relative)
            };

            var dictionaries =
                Application.Current.Resources.MergedDictionaries;

            int themeIndex = -1;

            for (int i = 0; i < dictionaries.Count; i++)
            {
                string source = dictionaries[i].Source == null
                    ? ""
                    : dictionaries[i].Source.ToString();

                if (source.EndsWith("LightTheme.xaml",
                        StringComparison.OrdinalIgnoreCase) ||
                    source.EndsWith("DarkTheme.xaml",
                        StringComparison.OrdinalIgnoreCase))
                {
                    themeIndex = i;
                    break;
                }
            }

            if (themeIndex >= 0)
            {
                dictionaries[themeIndex] = newTheme;
            }
            else
            {
                dictionaries.Add(newTheme);
            }

            _isDarkTheme = newDarkTheme;

            ThemeButton.Content = _isDarkTheme
                ? "Светлая тема"
                : "Тёмная тема";
        }

        // Кнопка выхода

        private void ExitButton_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Подтверждение закрытия приложения

        private void Window_Closing(
            object sender, CancelEventArgs e)
        {
            bool result = DialogWindow.Confirm(
                "Вы действительно хотите выйти из приложения?",
                "Подтверждение выхода",
                "Выйти");

            if (!result)
            {
                e.Cancel = true;
                return;
            }

            if (_timer != null)
            {
                _timer.Stop();
            }
        }
    }
}