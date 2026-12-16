using ElektronikaShop.Pages;
using System;
using System.ComponentModel;
using System.IO;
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

        // Папка для хранения настроек приложения

        private readonly string _settingsFolder =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "ElektronikaShop");

        // Конструктор главного окна

        public MainWindow()
        {
            InitializeComponent();

            LoadTheme();

            MainFrame.Navigate(new AuthPage(this));
        }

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

        // Загрузка главного окна

        private void Window_Loaded(
            object sender,
            RoutedEventArgs e)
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
            object sender,
            EventArgs e)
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
            object sender,
            NavigationEventArgs e)
        {
            Page page = e.Content as Page;

            if (page is AuthPage)
            {
                ClearUserInfo();

                PageTitle.Text = "Авторизация";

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
            object sender,
            RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        // ==========================================
        // РАБОТА С ТЕМАМИ
        // ==========================================

        // Переключение темы

        private void ThemeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                ApplyTheme(!_isDarkTheme);

                SaveTheme();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                DialogWindow.ShowMessage(
                    "Не удалось изменить тему приложения.",
                    "Ошибка",
                    MessageBoxImage.Error);
            }
        }

        // Применение темы

        private void ApplyTheme(bool isDark)
        {
            string themeUri = isDark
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

            // Поиск текущего словаря темы

            for (int i = 0; i < dictionaries.Count; i++)
            {
                string source = dictionaries[i].Source == null
                    ? ""
                    : dictionaries[i].Source.ToString();

                if (source.EndsWith(
                        "LightTheme.xaml",
                        StringComparison.OrdinalIgnoreCase) ||

                    source.EndsWith(
                        "DarkTheme.xaml",
                        StringComparison.OrdinalIgnoreCase))
                {
                    themeIndex = i;

                    break;
                }
            }

            // Замена старой темы

            if (themeIndex >= 0)
            {
                dictionaries[themeIndex] = newTheme;
            }
            else
            {
                dictionaries.Add(newTheme);
            }

            _isDarkTheme = isDark;

            // Изменение текста кнопки

            ThemeButton.Content = _isDarkTheme
                ? "Светлая тема"
                : "Тёмная тема";
        }

        // Сохранение выбранной темы

        private void SaveTheme()
        {
            try
            {
                // Создание папки настроек

                Directory.CreateDirectory(_settingsFolder);

                string filePath = Path.Combine(
                    _settingsFolder,
                    "theme.txt");

                string theme = _isDarkTheme
                    ? "Dark"
                    : "Light";

                File.WriteAllText(filePath, theme);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                DialogWindow.ShowMessage(
                    "Тема изменена, но сохранить настройки не удалось.",
                    "Настройки",
                    MessageBoxImage.Warning);
            }
        }

        // Загрузка сохранённой темы

        private void LoadTheme()
        {
            try
            {
                string filePath = Path.Combine(
                    _settingsFolder,
                    "theme.txt");

                bool darkTheme = false;

                // Проверка существования файла

                if (File.Exists(filePath))
                {
                    string savedTheme =
                        File.ReadAllText(filePath).Trim();

                    darkTheme = string.Equals(
                        savedTheme,
                        "Dark",
                        StringComparison.OrdinalIgnoreCase);
                }

                ApplyTheme(darkTheme);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                // При ошибке используется светлая тема из App.xaml

                _isDarkTheme = false;

                ThemeButton.Content = "Тёмная тема";
            }
        }

        // ==========================================
        // ЗАКРЫТИЕ ПРИЛОЖЕНИЯ
        // ==========================================

        private void ExitButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        // Подтверждение закрытия приложения

        private void Window_Closing(
            object sender,
            CancelEventArgs e)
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

                _timer.Tick -= Timer_Tick;
            }
        }
    }
}