using System.Windows;

namespace ElektronikaShop
{
    public partial class DialogWindow : Window
    {
        public DialogWindow(
            string message,
            string title,
            MessageBoxImage image,
            bool isConfirmation,
            string confirmText)
        {
            InitializeComponent();

            DialogTitle.Text = title;
            DialogMessage.Text = message;
            ConfirmButton.Content = confirmText;

            if (isConfirmation)
            {
                CancelButton.Visibility = Visibility.Visible;
            }
            else
            {
                ConfirmButton.IsDefault = true;
                ConfirmButton.IsCancel = true;
            }

            switch (image)
            {
                case MessageBoxImage.Error:

                    DialogIcon.Text = "×";

                    DialogIcon.SetResourceReference(
                        System.Windows.Controls.TextBlock.ForegroundProperty,
                        "DangerBrush");

                    break;

                case MessageBoxImage.Warning:

                    DialogIcon.Text = "!";
                    break;

                case MessageBoxImage.Question:

                    DialogIcon.Text = "?";
                    break;

                default:

                    DialogIcon.Text = "i";
                    break;
            }
        }

        private void ConfirmButton_Click(
            object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void CancelButton_Click(
            object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private static DialogWindow CreateDialog(
            string message,
            string title,
            MessageBoxImage image,
            bool isConfirmation,
            string confirmText)
        {
            var dialog = new DialogWindow(
                message,
                title,
                image,
                isConfirmation,
                confirmText);

            Window owner = Application.Current.MainWindow;

            if (owner != null && owner.IsVisible)
            {
                dialog.Owner = owner;
            }
            else
            {
                dialog.WindowStartupLocation =
                    WindowStartupLocation.CenterScreen;
            }

            return dialog;
        }

        public static void ShowMessage(
            string message,
            string title = "Уведомление",
            MessageBoxImage image = MessageBoxImage.Information)
        {
            var dialog = CreateDialog(
                message,
                title,
                image,
                false,
                "Понятно");

            dialog.ShowDialog();
        }

        public static bool Confirm(
            string message,
            string title = "Подтверждение",
            string confirmText = "Подтвердить")
        {
            var dialog = CreateDialog(
                message,
                title,
                MessageBoxImage.Question,
                true,
                confirmText);

            return dialog.ShowDialog() == true;
        }
    }
}