using ElektronikaShop.Pages;
using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ElektronikaShop
{
    public partial class ReviewsWindow : Window
    {
        private readonly int _productId;
        private readonly int _userId;

        private int? _editingReviewId;

        private bool _isAdmin;
        private bool _canReview;

        public ReviewsWindow(int productId)
        {
            InitializeComponent();

            _productId = productId;

            _userId = AuthPage.CurrentUserId ?? 0;

            LoadReviews();
        }

        // Загрузка отзывов

        private void LoadReviews()
        {
            ReviewPanel.Visibility = Visibility.Collapsed;

            ReviewsItemsControl.ItemsSource = null;

            _editingReviewId = null;
            _canReview = false;
            _isAdmin = false;

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    var user = db.Users
                        .AsNoTracking()
                        .FirstOrDefault(x =>
                            x.UserId == _userId &&
                            x.IsActive == true);

                    if (user == null ||
                        AuthPage.CurrentUserId != _userId)
                    {
                        MessageTextBlock.Text =
                            "Необходимо повторно авторизоваться.";

                        return;
                    }

                    _isAdmin = user.Role == "Администратор";

                    var product = db.Products
                        .AsNoTracking()
                        .FirstOrDefault(x =>
                            x.ProductId == _productId);

                    if (product == null)
                    {
                        MessageTextBlock.Text =
                            "Товар не найден.";

                        return;
                    }

                    ProductNameTextBlock.Text = product.Name;

                    var reviews = db.Reviews
                        .AsNoTracking()
                        .Where(x => x.ProductId == _productId)
                        .OrderByDescending(x => x.CreatedAt)
                        .Select(x => new
                        {
                            x.ReviewId,
                            x.UserId,
                            x.Rating,
                            x.Comment,
                            x.CreatedAt,
                            x.Users.Fio,
                            x.Users.Login
                        })
                        .ToList();

                    // Расчёт среднего рейтинга

                    double averageRating = reviews.Count > 0
                        ? reviews.Average(x => (double)x.Rating)
                        : 0;

                    RatingTextBlock.Text = reviews.Count > 0
                        ? $"★ {averageRating:F1} из 5"
                        : "Нет оценок";

                    ReviewsCountTextBlock.Text =
                        "Отзывов: " + reviews.Count;

                    EmptyTextBlock.Visibility =
                        reviews.Count == 0
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                    // Подготовка данных для отображения

                    ReviewsItemsControl.ItemsSource =
                        reviews.Select(x => new ReviewViewModel
                        {
                            ReviewId = x.ReviewId,

                            UserId = x.UserId,

                            AuthorName = string.IsNullOrWhiteSpace(x.Fio)
                                ? x.Login
                                : x.Fio,

                            Rating = x.Rating,

                            Comment = x.Comment ?? "",

                            CreatedAt = x.CreatedAt,

                            Stars = new string('★', x.Rating) +
                                    new string('☆', 5 - x.Rating),

                            EditVisibility =
                                x.UserId == _userId && !_isAdmin
                                ? Visibility.Visible
                                : Visibility.Collapsed,

                            DeleteVisibility =
                                x.UserId == _userId || _isAdmin
                                ? Visibility.Visible
                                : Visibility.Collapsed

                        }).ToList();

                    ClearFields();

                    // Администратор может модерировать отзывы

                    if (_isAdmin)
                    {
                        MessageTextBlock.Text =
                            "Режим администратора. " +
                            "Вы можете удалять отзывы.";

                        return;
                    }

                    // Проверяем наличие выполненного заказа

                    _canReview = user.Role == "Пользователь" &&
                        product.IsActive &&
                        db.OrderItems.Any(x =>
                            x.ProductId == _productId &&
                            x.Orders.UserId == _userId &&
                            x.Orders.Status == "Выполнен");

                    // Проверяем существующий отзыв

                    bool hasReview = reviews.Any(x =>
                        x.UserId == _userId);

                    if (hasReview)
                    {
                        MessageTextBlock.Text =
                            "Вы уже оставили отзыв на этот товар.";

                        return;
                    }

                    if (!_canReview)
                    {
                        MessageTextBlock.Text =
                            "Оставить отзыв можно после получения товара.";

                        return;
                    }

                    ReviewPanel.Visibility = Visibility.Visible;

                    MessageTextBlock.Text = "";
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Добавление или редактирование отзыва

        private void SaveReviewButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isAdmin || !_canReview)
                return;

            if (RatingComboBox.SelectedIndex < 0)
            {
                DialogWindow.ShowMessage(
                    "Выберите оценку товара.",
                    "Проверка данных",
                    MessageBoxImage.Warning);

                return;
            }

            string comment = CommentTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(comment))
            {
                DialogWindow.ShowMessage(
                    "Введите текст отзыва.",
                    "Проверка данных",
                    MessageBoxImage.Warning);

                return;
            }

            if (comment.Length > 1000)
            {
                DialogWindow.ShowMessage(
                    "Комментарий не должен превышать 1000 символов.",
                    "Проверка данных",
                    MessageBoxImage.Warning);

                return;
            }

            byte rating =
                (byte)(RatingComboBox.SelectedIndex + 1);

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    // Повторная проверка пользователя

                    bool allowed =
                        AuthPage.CurrentUserId == _userId &&
                        db.Users.Any(x =>
                            x.UserId == _userId &&
                            x.IsActive == true &&
                            x.Role == "Пользователь");

                    if (!allowed)
                    {
                        DialogWindow.ShowMessage(
                            "У вас нет доступа к операции.",
                            "Ошибка");

                        return;
                    }

                    // Проверка покупки

                    bool purchased = db.OrderItems.Any(x =>
                        x.ProductId == _productId &&
                        x.Products.IsActive == true &&
                        x.Orders.UserId == _userId &&
                        x.Orders.Status == "Выполнен");

                    if (!purchased)
                    {
                        DialogWindow.ShowMessage(
                            "Оставить отзыв можно после получения товара.",
                            "Отзывы");

                        return;
                    }

                    bool isEditing = _editingReviewId.HasValue;

                    if (isEditing)
                    {
                        // Редактирование собственного отзыва

                        int reviewId = _editingReviewId.Value;

                        var review = db.Reviews.FirstOrDefault(x =>
                            x.ReviewId == reviewId &&
                            x.UserId == _userId &&
                            x.ProductId == _productId);

                        if (review == null)
                        {
                            DialogWindow.ShowMessage(
                                "Отзыв не найден.",
                                "Отзывы");

                            LoadReviews();

                            return;
                        }

                        review.Rating = rating;

                        review.Comment = comment;
                    }
                    else
                    {
                        // Проверка повторного отзыва

                        bool exists = db.Reviews.Any(x =>
                            x.ProductId == _productId &&
                            x.UserId == _userId);

                        if (exists)
                        {
                            DialogWindow.ShowMessage(
                                "Вы уже оставляли отзыв на этот товар.",
                                "Отзывы");

                            LoadReviews();

                            return;
                        }

                        var review = new Reviews
                        {
                            ProductId = _productId,

                            UserId = _userId,

                            Rating = rating,

                            Comment = comment,

                            CreatedAt = DateTime.Now
                        };

                        db.Reviews.Add(review);
                    }

                    db.SaveChanges();

                    DialogWindow.ShowMessage(
                        isEditing
                            ? "Отзыв успешно изменён."
                            : "Отзыв успешно опубликован.",
                        "Отзывы");
                }

                LoadReviews();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Переход в режим редактирования

        private void EditReviewButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var button = sender as Button;

            var review = button?.Tag as ReviewViewModel;

            if (review == null ||
                review.UserId != _userId ||
                _isAdmin)
            {
                return;
            }

            if (!_canReview)
            {
                DialogWindow.ShowMessage(
                    "Редактирование этого отзыва недоступно.",
                    "Отзывы");

                return;
            }

            _editingReviewId = review.ReviewId;

            ReviewPanel.Visibility = Visibility.Visible;

            FormTitleTextBlock.Text = "Редактирование отзыва";

            RatingComboBox.SelectedIndex = review.Rating - 1;

            CommentTextBox.Text = review.Comment;

            SaveReviewButton.Content = "Сохранить";

            CancelEditButton.Visibility = Visibility.Visible;

            MessageTextBlock.Text = "";

            CommentTextBox.Focus();
        }

        // Удаление отзыва

        private void DeleteReviewButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var button = sender as Button;

            var selected = button?.Tag as ReviewViewModel;

            if (selected == null)
                return;

            bool result = DialogWindow.Confirm(
                "Вы действительно хотите удалить отзыв?",
                "Удаление отзыва",
                "Удалить");

            if (!result)
                return;

            try
            {
                using (var db = new DB_ElektronikaShopEntities())
                {
                    var user = db.Users.FirstOrDefault(x =>
                        x.UserId == _userId &&
                        x.IsActive == true);

                    if (user == null ||
                        AuthPage.CurrentUserId != _userId)
                    {
                        DialogWindow.ShowMessage(
                            "Доступ запрещён.",
                            "Ошибка");

                        return;
                    }

                    var review = db.Reviews.FirstOrDefault(x =>
                        x.ReviewId == selected.ReviewId &&
                        x.ProductId == _productId);

                    if (review == null)
                    {
                        DialogWindow.ShowMessage(
                            "Отзыв уже удалён.",
                            "Отзывы");

                        LoadReviews();

                        return;
                    }

                    // Удаление доступно автору и администратору

                    if (review.UserId != _userId &&
                        user.Role != "Администратор")
                    {
                        DialogWindow.ShowMessage(
                            "Вы не можете удалить чужой отзыв.",
                            "Ошибка");

                        return;
                    }

                    db.Reviews.Remove(review);

                    db.SaveChanges();
                }

                DialogWindow.ShowMessage(
                    "Отзыв успешно удалён.",
                    "Отзывы");

                LoadReviews();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Отмена редактирования

        private void CancelEditButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadReviews();
        }

        // Очистка полей

        private void ClearFields()
        {
            _editingReviewId = null;

            RatingComboBox.SelectedIndex = -1;

            CommentTextBox.Clear();

            FormTitleTextBlock.Text = "Оставить отзыв";

            SaveReviewButton.Content = "Опубликовать";

            CancelEditButton.Visibility = Visibility.Collapsed;
        }

        // Закрытие окна

        private void CloseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        // Обработка ошибок

        private void ShowError(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            DialogWindow.ShowMessage(
                "Не удалось выполнить операцию с отзывами.",
                "Ошибка",
                MessageBoxImage.Error);
        }
    }

    // Данные для отображения отзыва

    public class ReviewViewModel
    {
        public int ReviewId { get; set; }

        public int UserId { get; set; }

        public string AuthorName { get; set; }

        public byte Rating { get; set; }

        public string Comment { get; set; }

        public DateTime CreatedAt { get; set; }

        public string Stars { get; set; }

        public Visibility EditVisibility { get; set; }

        public Visibility DeleteVisibility { get; set; }
    }
}