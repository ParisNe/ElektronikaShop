using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Win32;

namespace ElektronikaShop.Pages
{
    public partial class ReportsPage : Page
    {
        private readonly MainWindow _mainWindow;

        private List<Orders> _orders =
            new List<Orders>();

        private bool _dataLoaded;

        public ReportsPage(MainWindow mainWindow)
        {
            InitializeComponent();

            _mainWindow = mainWindow;

            LoadOrders();
        }

        // Получение начальной даты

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

        // Получение названия периода

        private string GetPeriodName()
        {
            var item =
                PeriodComboBox.SelectedItem as ComboBoxItem;

            return item != null
                ? item.Content.ToString()
                : "За всё время";
        }

        // Получение выбранного статуса

        private string GetStatusName()
        {
            var item =
                StatusComboBox.SelectedItem as ComboBoxItem;

            return item != null
                ? item.Content.ToString()
                : "Все статусы";
        }

        // Подсчёт суммы выполненных заказов

        private decimal GetTotal()
        {
            return _orders
                .Where(x => x.Status == "Выполнен")
                .Sum(x => x.TotalAmount);
        }

        // Загрузка заказов

        private void LoadOrders()
        {
            if (OrdersDataGrid == null ||
                PeriodComboBox == null ||
                StatusComboBox == null ||
                MessageTextBlock == null)
            {
                return;
            }

            _dataLoaded = false;

            try
            {
                IQueryable<Orders> query = Core.Context.Orders
                    .AsNoTracking();

                DateTime? startDate = GetStartDate();

                if (startDate.HasValue)
                {
                    DateTime start = startDate.Value;

                    DateTime end =
                        DateTime.Today.AddDays(1);

                    query = query.Where(x =>
                        x.CreatedAt >= start &&
                        x.CreatedAt < end);
                }

                if (StatusComboBox.SelectedIndex > 0)
                {
                    string status = GetStatusName();

                    query = query.Where(x =>
                        x.Status == status);
                }

                _orders = query
                    .OrderByDescending(x => x.CreatedAt)
                    .ToList();

                OrdersDataGrid.ItemsSource = _orders;

                OrdersCountTextBlock.Text =
                    _orders.Count.ToString();

                TotalTextBlock.Text =
                    $"{GetTotal():N2} ₽";

                MessageTextBlock.Text =
                    "Данные готовы к сохранению.";

                _dataLoaded = true;
            }
            catch (Exception ex)
            {
                _orders.Clear();

                OrdersDataGrid.ItemsSource = null;

                OrdersCountTextBlock.Text = "—";
                TotalTextBlock.Text = "—";

                MessageTextBlock.Text =
                    "Не удалось загрузить данные.";

                ShowError(ex);
            }
        }

        // Изменение фильтров

        private void Filter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            LoadOrders();
        }

        private void RefreshButton_Click(
            object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void ResetButton_Click(
            object sender, RoutedEventArgs e)
        {
            PeriodComboBox.SelectedIndex = 0;
            StatusComboBox.SelectedIndex = 0;

            LoadOrders();
        }

        // Проверка наличия данных

        private bool CanExport()
        {
            if (!_dataLoaded || _orders.Count == 0)
            {
                DialogWindow.ShowMessage(
                    "Нет данных для формирования отчёта.",
                    "Предупреждение",
                    MessageBoxImage.Warning);

                return false;
            }

            return true;
        }

        // Экспорт в Excel

        private void ExportExcelButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (!CanExport())
                return;

            var dialog = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",

                FileName =
                    "Отчёт_по_заказам_" +
                    DateTime.Now.ToString("yyyy-MM-dd") +
                    ".xlsx",

                DefaultExt = ".xlsx",

                AddExtension = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var sheet =
                        workbook.Worksheets.Add("Заказы");

                    // Заголовок

                    sheet.Range("A1:G1").Merge();

                    sheet.Cell(1, 1).Value =
                        "Отчёт по заказам";

                    sheet.Cell(1, 1)
                        .Style.Font.Bold = true;

                    sheet.Cell(1, 1)
                        .Style.Font.FontSize = 18;

                    sheet.Cell(2, 1).Value =
                        "Дата формирования:";

                    sheet.Cell(2, 2).Value =
                        DateTime.Now.ToString(
                            "dd.MM.yyyy HH:mm");

                    sheet.Cell(3, 1).Value = "Период:";
                    sheet.Cell(3, 2).Value = GetPeriodName();

                    sheet.Cell(4, 1).Value = "Статус:";
                    sheet.Cell(4, 2).Value = GetStatusName();

                    // Заголовки таблицы

                    string[] headers =
                    {
                        "ID",
                        "Номер заказа",
                        "Покупатель (ID)",
                        "Статус",
                        "Адрес доставки",
                        "Сумма, руб.",
                        "Дата"
                    };

                    for (int i = 0; i < headers.Length; i++)
                    {
                        sheet.Cell(6, i + 1).Value =
                            headers[i];
                    }

                    var header = sheet.Range("A6:G6");

                    header.Style.Font.Bold = true;

                    header.Style.Font.FontColor =
                        XLColor.White;

                    header.Style.Fill.BackgroundColor =
                        XLColor.FromHtml("#475569");

                    // Заполнение таблицы

                    int row = 7;

                    foreach (var order in _orders)
                    {
                        sheet.Cell(row, 1).Value =
                            order.OrderId;

                        sheet.Cell(row, 2).Value =
                            order.OrderNumber;

                        sheet.Cell(row, 3).Value =
                            order.UserId;

                        sheet.Cell(row, 4).Value =
                            order.Status;

                        sheet.Cell(row, 5).Value =
                            order.DeliveryAddress;

                        sheet.Cell(row, 6).Value =
                            order.TotalAmount;

                        sheet.Cell(row, 7).Value =
                            order.CreatedAt;

                        row++;
                    }

                    // Форматирование таблицы

                    sheet.Range(7, 6, row - 1, 6)
                        .Style.NumberFormat.Format =
                        "#,##0.00";

                    sheet.Range(7, 7, row - 1, 7)
                        .Style.DateFormat.Format =
                        "dd.MM.yyyy HH:mm";

                    sheet.Range(6, 1, row - 1, 7)
                        .SetAutoFilter();

                    sheet.SheetView.FreezeRows(6);

                    // Итоговые значения

                    row++;

                    sheet.Cell(row, 1).Value =
                        "Количество заказов:";

                    sheet.Cell(row, 2).Value =
                        _orders.Count;

                    row++;

                    sheet.Cell(row, 1).Value =
                        "Сумма выполненных заказов:";

                    sheet.Cell(row, 6).Value =
                        GetTotal();

                    sheet.Cell(row, 6)
                        .Style.NumberFormat.Format =
                        "#,##0.00";

                    sheet.Range(row, 1, row, 7)
                        .Style.Font.Bold = true;

                    sheet.Columns().AdjustToContents();

                    sheet.Column(5).Width = 45;

                    sheet.Column(5).Style.Alignment
                        .WrapText = true;

                    sheet.Rows(7, row - 2)
                        .AdjustToContents();

                    workbook.SaveAs(dialog.FileName);
                }

                ShowSuccess("Excel", dialog.FileName);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Экспорт в Word

        private void ExportWordButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (!CanExport())
                return;

            var dialog = new SaveFileDialog
            {
                Filter = "Word (*.docx)|*.docx",

                FileName =
                    "Отчёт_по_заказам_" +
                    DateTime.Now.ToString("yyyy-MM-dd") +
                    ".docx",

                DefaultExt = ".docx",

                AddExtension = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (var document =
                    WordprocessingDocument.Create(
                        dialog.FileName,
                        WordprocessingDocumentType.Document))
                {
                    var mainPart =
                        document.AddMainDocumentPart();

                    var body = new Body();

                    mainPart.Document =
                        new Document(body);

                    // Заголовок отчёта

                    AddParagraph(
                        body,
                        "Отчёт по заказам",
                        true,
                        "36");

                    AddParagraph(
                        body,
                        "Дата формирования: " +
                        DateTime.Now.ToString(
                            "dd.MM.yyyy HH:mm"));

                    AddParagraph(
                        body,
                        "Период: " + GetPeriodName());

                    AddParagraph(
                        body,
                        "Статус: " + GetStatusName());

                    // Итоговые показатели

                    AddParagraph(
                        body,
                        "Количество заказов: " +
                        _orders.Count,
                        true);

                    AddParagraph(
                        body,
                        $"Сумма выполненных заказов: " +
                        $"{GetTotal():N2} руб.",
                        true);

                    AddParagraph(
                        body,
                        "Список заказов",
                        true,
                        "28");

                    // Создание таблицы

                    var table = new Table();

                    var properties = new TableProperties(
                        new TableWidth
                        {
                            Width = "5000",
                            Type = TableWidthUnitValues.Pct
                        },

                        new TableBorders(
                            new TopBorder
                            {
                                Val = BorderValues.Single,
                                Size = 4
                            },

                            new BottomBorder
                            {
                                Val = BorderValues.Single,
                                Size = 4
                            },

                            new LeftBorder
                            {
                                Val = BorderValues.Single,
                                Size = 4
                            },

                            new RightBorder
                            {
                                Val = BorderValues.Single,
                                Size = 4
                            },

                            new InsideHorizontalBorder
                            {
                                Val = BorderValues.Single,
                                Size = 4
                            },

                            new InsideVerticalBorder
                            {
                                Val = BorderValues.Single,
                                Size = 4
                            }));

                    table.Append(properties);

                    // Заголовки столбцов

                    var headerRow = new TableRow();

                    headerRow.Append(
                        new TableRowProperties(
                            new TableHeader()));

                    headerRow.Append(
                        CreateCell("Номер заказа", true),
                        CreateCell("Статус", true),
                        CreateCell("Адрес", true),
                        CreateCell("Сумма, руб.", true),
                        CreateCell("Дата", true));

                    table.Append(headerRow);

                    // Заполнение таблицы

                    foreach (var order in _orders)
                    {
                        var row = new TableRow();

                        row.Append(
                            CreateCell(order.OrderNumber),

                            CreateCell(order.Status),

                            CreateCell(order.DeliveryAddress),

                            CreateCell(
                                order.TotalAmount.ToString("N2")),

                            CreateCell(
                                order.CreatedAt.ToString()));

                        table.Append(row);
                    }

                    body.Append(table);

                    mainPart.Document.Save();
                }

                ShowSuccess("Word", dialog.FileName);
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        // Создание абзаца Word

        private void AddParagraph(
            Body body,
            string text,
            bool bold = false,
            string fontSize = "24")
        {
            var runProperties = new RunProperties();

            runProperties.Append(
                new RunFonts
                {
                    Ascii = "Arial",
                    HighAnsi = "Arial"
                });

            if (bold)
            {
                runProperties.Append(new Bold());
            }

            runProperties.Append(
                new FontSize
                {
                    Val = fontSize
                });

            var run = new Run(
                runProperties,
                new Text(text ?? ""));

            body.Append(new Paragraph(run));
        }

        // Создание ячейки таблицы Word

        private TableCell CreateCell(
            string text,
            bool header = false)
        {
            var properties = new RunProperties();

            properties.Append(
                new RunFonts
                {
                    Ascii = "Arial",
                    HighAnsi = "Arial"
                });

            if (header)
            {
                properties.Append(new Bold());

                properties.Append(
                    new Color
                    {
                        Val = "FFFFFF"
                    });
            }

            properties.Append(
                new FontSize
                {
                    Val = "20"
                });

            var cell = new TableCell();

            if (header)
            {
                cell.Append(
                    new TableCellProperties(
                        new Shading
                        {
                            Fill = "475569",
                            Val = ShadingPatternValues.Clear
                        }));
            }

            cell.Append(
                new Paragraph(
                    new Run(
                        properties,
                        new Text(text ?? ""))));

            return cell;
        }

        // Успешное сохранение

        private void ShowSuccess(
            string format,
            string fileName)
        {
            MessageTextBlock.Text =
                "Отчёт сохранён: " + fileName;

            DialogWindow.ShowMessage(
                format + "-отчёт успешно сохранён.\n\n" +
                fileName,
                "Отчёт сформирован",
                MessageBoxImage.Information);
        }

        // Обработка ошибок

        private void ShowError(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            DialogWindow.ShowMessage(
                "Не удалось сформировать отчёт.\n\n" +
                "Проверьте подключение к базе данных, " +
                "доступ к папке и не открыт ли файл " +
                "в другой программе.",
                "Ошибка",
                MessageBoxImage.Error);
        }
    }
}