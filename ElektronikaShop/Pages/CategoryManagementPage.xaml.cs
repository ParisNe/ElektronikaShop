using System;
using System.Linq;
using System.Data.Entity;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop.Pages
{
    public partial class CategoryManagementPage : Page
    {
        private readonly MainWindow _mainWindow;

        public CategoryManagementPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            LoadCategories();
        }

        // Загрузка активных категорий

        private void LoadCategories()
        {
            try
            {
                var categories = Core.Context.Categories
                    .Where(x => x.IsActive == true)
                    .OrderBy(x => x.Name)
                    .ToList();

                CategoriesDataGrid.ItemsSource = categories;

                MessageTextBlock.Text =
                    "Всего категорий: " + categories.Count;

                ClearFields();
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Добавление категории

        private void AddButton_Click(
            object sender, RoutedEventArgs e)
        {
            string name = NameTextBox.Text.Trim();

            string description =
                DescriptionTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                ShowMessage("Введите название категории.");

                NameTextBox.Focus();

                return;
            }

            Categories category = null;

            try
            {
                bool categoryExists =
                    Core.Context.Categories.Any(x =>
                        x.Name == name);

                if (categoryExists)
                {
                    ShowMessage(
                        "Категория с таким названием уже существует.");

                    return;
                }

                category = new Categories
                {
                    Name = name,
                    Description = description,
                    IsActive = true
                };

                Core.Context.Categories.Add(category);

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                if (category != null &&
                    Core.Context.Entry(category).State ==
                    EntityState.Added)
                {
                    Core.Context.Entry(category).State =
                        EntityState.Detached;
                }

                ShowDatabaseError(ex);

                return;
            }

            LoadCategories();

            DialogWindow.ShowMessage(
                "Новая категория успешно добавлена.",
                "Добавление категории");
        }

        // Выбор категории в таблице

        private void CategoriesDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            var category =
                CategoriesDataGrid.SelectedItem as Categories;

            if (category == null)
            {
                EditButton.IsEnabled = false;
                DeleteButton.IsEnabled = false;

                return;
            }

            NameTextBox.Text = category.Name;

            DescriptionTextBox.Text =
                category.Description ?? "";

            EditButton.IsEnabled = true;

            DeleteButton.IsEnabled = true;
        }

        // Редактирование категории

        private void EditButton_Click(
            object sender, RoutedEventArgs e)
        {
            var category =
                CategoriesDataGrid.SelectedItem as Categories;

            if (category == null)
            {
                ShowMessage(
                    "Выберите категорию для редактирования.");

                return;
            }

            string name = NameTextBox.Text.Trim();

            string description =
                DescriptionTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                ShowMessage("Введите название категории.");

                NameTextBox.Focus();

                return;
            }

            string oldName = category.Name;
            string oldDescription = category.Description;

            try
            {
                bool categoryExists =
                    Core.Context.Categories.Any(x =>
                        x.Name == name &&
                        x.CategoryId != category.CategoryId);

                if (categoryExists)
                {
                    ShowMessage(
                        "Категория с таким названием уже существует.");

                    return;
                }

                category.Name = name;

                category.Description = description;

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                category.Name = oldName;
                category.Description = oldDescription;

                ShowDatabaseError(ex);

                return;
            }

            LoadCategories();

            DialogWindow.ShowMessage(
                "Изменения успешно сохранены.",
                "Редактирование категории");
        }

        // Логическое удаление категории

        private void DeleteButton_Click(
            object sender, RoutedEventArgs e)
        {
            var category =
                CategoriesDataGrid.SelectedItem as Categories;

            if (category == null)
            {
                ShowMessage(
                    "Выберите категорию для удаления.");

                return;
            }

            try
            {
                bool hasProducts =
                    Core.Context.Products.Any(x =>
                        x.CategoryId == category.CategoryId &&
                        x.IsActive == true);

                if (hasProducts)
                {
                    DialogWindow.ShowMessage(
                        "Нельзя удалить категорию, " +
                        "в которой находятся активные товары.\n\n" +
                        "Сначала перенесите товары в другую " +
                        "категорию или удалите их из каталога.",
                        "Удаление невозможно",
                        MessageBoxImage.Warning);

                    return;
                }

                bool result = DialogWindow.Confirm(
                    "Вы действительно хотите удалить категорию «" +
                    category.Name + "»?",
                    "Подтверждение удаления",
                    "Удалить");

                if (!result)
                    return;

                category.IsActive = false;

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                category.IsActive = true;

                ShowDatabaseError(ex);

                return;
            }

            LoadCategories();

            DialogWindow.ShowMessage(
                "Категория успешно удалена из каталога.",
                "Удаление категории");
        }

        // Обновление списка

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadCategories();
        }

        // Очистка формы

        private void ClearButton_Click(
            object sender, RoutedEventArgs e)
        {
            ClearFields();

            NameTextBox.Focus();
        }

        private void ClearFields()
        {
            CategoriesDataGrid.SelectedItem = null;

            NameTextBox.Clear();

            DescriptionTextBox.Clear();

            EditButton.IsEnabled = false;

            DeleteButton.IsEnabled = false;
        }

        // Предупреждения

        private void ShowMessage(string message)
        {
            DialogWindow.ShowMessage(
                message,
                "Предупреждение",
                MessageBoxImage.Warning);
        }

        // Ошибки базы данных

        private void ShowDatabaseError(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            DialogWindow.ShowMessage(
                "Не удалось выполнить операцию. " +
                "Проверьте введённые данные " +
                "и подключение к базе данных.",
                "Ошибка",
                MessageBoxImage.Error);
        }
    }
}