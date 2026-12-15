using Microsoft.Win32;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace ElektronikaShop.Pages
{
    public partial class ProductManagementPage : Page
    {
        private readonly MainWindow _mainWindow;

        private string _imagePath;

        // Просмотр и модерация отзывов

        private void ReviewsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var product = ProductsDataGrid.SelectedItem as Products;

            if (product == null)
            {
                DialogWindow.ShowMessage(
                    "Выберите товар для просмотра отзывов.",
                    "Отзывы",
                    MessageBoxImage.Warning);

                return;
            }

            var window = new ReviewsWindow(product.ProductId);

            window.Owner = _mainWindow;

            window.ShowDialog();
        }

        public ProductManagementPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            LoadCategories();
            LoadProducts();
        }

        // Загрузка категорий

        private void LoadCategories()
        {
            try
            {
                CategoryComboBox.ItemsSource =
                    Core.Context.Categories
                    .Where(x => x.IsActive == true)
                    .OrderBy(x => x.Name)
                    .ToList();
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Загрузка товаров

        private void LoadProducts()
        {
            try
            {
                var products = Core.Context.Products
                    .Where(x => x.IsActive == true)
                    .OrderBy(x => x.Name)
                    .ToList();

                ProductsDataGrid.ItemsSource = products;

                MessageTextBlock.Text =
                    "Всего товаров: " + products.Count;

                ClearFields();
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        // Проверка данных товара

        private bool ValidateFields(
            out decimal price,
            out int stock)
        {
            price = 0;
            stock = 0;

            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                ShowMessage("Введите название товара.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(BrandTextBox.Text))
            {
                ShowMessage("Введите бренд товара.");
                return false;
            }

            if (!decimal.TryParse(
                PriceTextBox.Text, out price) ||
                price < 0 || price > 10000000)
            {
                ShowMessage(
                    "Цена должна быть от 0 до 10 000 000 рублей.");

                return false;
            }

            if (!int.TryParse(
                StockTextBox.Text, out stock) ||
                stock < 0 || stock > 1000000)
            {
                ShowMessage(
                    "Количество должно быть от 0 до 1 000 000.");

                return false;
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                ShowMessage("Выберите категорию.");
                return false;
            }

            return true;
        }

        // Заполнение данных товара

        private void FillProduct(
            Products product,
            decimal price,
            int stock)
        {
            product.Name = NameTextBox.Text.Trim();

            product.Brand = BrandTextBox.Text.Trim();

            product.Description =
                DescriptionTextBox.Text.Trim();

            product.Price = price;

            product.StockQuantity = stock;

            product.CategoryId =
                (int)CategoryComboBox.SelectedValue;

            product.ImagePath = _imagePath;
        }

        // Добавление товара

        private void AddButton_Click(
            object sender, RoutedEventArgs e)
        {
            decimal price;
            int stock;

            if (!ValidateFields(out price, out stock))
                return;

            var product = new Products
            {
                Sku = "SKU-" + DateTime.Now.Ticks,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            FillProduct(product, price, stock);

            try
            {
                Core.Context.Products.Add(product);

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                if (Core.Context.Entry(product).State ==
                    EntityState.Added)
                {
                    Core.Context.Entry(product).State =
                        EntityState.Detached;
                }

                ShowDatabaseError(ex);
                return;
            }

            LoadProducts();

            DialogWindow.ShowMessage(
                "Товар успешно добавлен.",
                "Добавление товара");
        }

        // Выбор товара в таблице

        private void ProductsDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            var product =
                ProductsDataGrid.SelectedItem as Products;

            EditButton.IsEnabled = product != null;
            DeleteButton.IsEnabled = product != null;

            if (product == null)
                return;

            NameTextBox.Text = product.Name;

            BrandTextBox.Text = product.Brand;

            DescriptionTextBox.Text =
                product.Description ?? "";

            PriceTextBox.Text = product.Price.ToString();

            StockTextBox.Text =
                product.StockQuantity.ToString();

            CategoryComboBox.SelectedValue =
                product.CategoryId;

            _imagePath = product.ImagePath;

            LoadImage();
        }

        // Редактирование товара

        private void EditProductButton_Click(
            object sender, RoutedEventArgs e)
        {
            var product =
                ProductsDataGrid.SelectedItem as Products;

            if (product == null)
            {
                ShowMessage("Выберите товар.");
                return;
            }

            decimal price;
            int stock;

            if (!ValidateFields(out price, out stock))
                return;

            var oldValues =
                Core.Context.Entry(product)
                    .CurrentValues.Clone();

            try
            {
                FillProduct(product, price, stock);

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                Core.Context.Entry(product)
                    .CurrentValues.SetValues(oldValues);

                ShowDatabaseError(ex);
                return;
            }

            LoadProducts();

            DialogWindow.ShowMessage(
                "Изменения успешно сохранены.",
                "Редактирование товара");
        }

        // Логическое удаление

        private void DeleteButton_Click(
            object sender, RoutedEventArgs e)
        {
            var product =
                ProductsDataGrid.SelectedItem as Products;

            if (product == null)
            {
                ShowMessage("Выберите товар для удаления.");
                return;
            }

            if (!DialogWindow.Confirm(
                "Вы действительно хотите удалить товар «" +
                product.Name + "»?",
                "Подтверждение удаления",
                "Удалить"))
            {
                return;
            }

            try
            {
                product.IsActive = false;

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                product.IsActive = true;

                ShowDatabaseError(ex);
                return;
            }

            LoadProducts();

            DialogWindow.ShowMessage(
                "Товар удалён из каталога.",
                "Удаление товара");
        }

        // Выбор изображения

        private void SelectImageButton_Click(
            object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение товара",

                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "ElektronikaShop",
                    "ProductImages");

                Directory.CreateDirectory(folder);

                string fileName =
                    Guid.NewGuid().ToString() +
                    Path.GetExtension(dialog.FileName);

                string destination =
                    Path.Combine(folder, fileName);

                File.Copy(dialog.FileName, destination);

                _imagePath = destination;

                LoadImage();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                DialogWindow.ShowMessage(
                    "Не удалось загрузить изображение.",
                    "Ошибка",
                    MessageBoxImage.Error);
            }
        }

        // Отображение изображения

        private void LoadImage()
        {
            ProductImage.Source = null;

            if (string.IsNullOrWhiteSpace(_imagePath))
                return;

            try
            {
                var image = new BitmapImage();

                image.BeginInit();

                image.CacheOption =
                    BitmapCacheOption.OnLoad;

                image.UriSource = new Uri(
                    _imagePath,
                    UriKind.RelativeOrAbsolute);

                image.EndInit();

                ProductImage.Source = image;
            }
            catch
            {
                ProductImage.Source = null;
            }
        }

        // Удаление изображения из карточки

        private void RemoveImageButton_Click(
            object sender, RoutedEventArgs e)
        {
            _imagePath = null;

            ProductImage.Source = null;
        }

        // Обновление списка

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadCategories();
            LoadProducts();
        }

        // Очистка формы

        private void ClearButton_Click(
            object sender, RoutedEventArgs e)
        {
            ClearFields();
        }

        private void ClearFields()
        {
            ProductsDataGrid.SelectedItem = null;

            NameTextBox.Clear();
            BrandTextBox.Clear();
            DescriptionTextBox.Clear();
            PriceTextBox.Clear();
            StockTextBox.Clear();

            CategoryComboBox.SelectedIndex = -1;

            _imagePath = null;

            ProductImage.Source = null;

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
                "Проверьте данные и подключение к базе данных.",
                "Ошибка",
                MessageBoxImage.Error);
        }
    }
}