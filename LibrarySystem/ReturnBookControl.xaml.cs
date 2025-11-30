using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LibrarySystem.Models;

namespace LibrarySystem
{
    public partial class ReturnBookControl : UserControl
    {
        private BorrowRecord? currentRecord;
        private int overdueDays = 0;

        public ReturnBookControl()
        {
            InitializeComponent();
        }

        private void BookIdTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                currentRecord = null;
                overdueDays = 0;
                BorrowerInfoText.Text = string.Empty;
                BookInfoText.Text = string.Empty;
                DatesInfoText.Text = string.Empty;
                ConditionFeeText.Text = "Condition Fee: ₱0";
                LateFeeTextBlock.Text = "Overdue: ₱0";
                TotalPaymentTextBox.Text = string.Empty;

                if (!int.TryParse(BookIdTextBox.Text.Trim(), out var bookId)) return;

                var record = DatabaseHelper.GetAllBorrowRecords()
                    .FirstOrDefault(r => r.BookId == bookId && r.Status == "Issued");
                if (record == null) return;
                currentRecord = record;

                var student = DatabaseHelper.GetStudentById(record.StudentId);
                var book = DatabaseHelper.GetBookById(record.BookId);
                BorrowerInfoText.Text = student != null ? $"Borrower: {student.FullName} ({student.StudentId}) • {student.Email}" : "Borrower: Unknown";
                BookInfoText.Text = book != null ? $"Book: {book.Title} • {book.Author}" : "Book: Unknown";
                DatesInfoText.Text = $"Issued: {record.IssueDate:yyyy-MM-dd} • Due: {record.DueDate:yyyy-MM-dd}";

                overdueDays = Math.Max(0, (DateTime.Now.Date - record.DueDate.Date).Days);
                var overdueFee = overdueDays * 10; // ₱10 per day, linear
                LateFeeTextBlock.Text = $"Overdue: ₱{overdueFee}";
                UpdateTotalPayment();
            }
            catch { }
        }

        private void ReturnBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentRecord == null)
            {
                MessageBox.Show("Record not found or already returned.", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var condition = (ReturnConditionCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Good Condition";
            var totalFee = 0m;
            decimal.TryParse(TotalPaymentTextBox.Text, out totalFee);

            if (DatabaseHelper.ReturnBookWithCondition(currentRecord.Id, condition, totalFee))
            {
                var book = DatabaseHelper.GetBookById(currentRecord.BookId);
                MessageBox.Show($"Book '{book?.Title}' returned successfully!", "Success",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                ClearButton_Click(sender, e);
            }
            else
            {
                MessageBox.Show("Failed to return book. Please try again.", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            BookIdTextBox.Clear();
            LateFeeTextBlock.Text = "Overdue: ₱0";
            ConditionFeeText.Text = "Condition Fee: ₱0";
            TotalPaymentTextBox.Text = string.Empty;
            currentRecord = null;
        }

        private void ReturnConditionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateTotalPayment();
        }

        private void UpdateTotalPayment()
        {
            var overdueFee = overdueDays * 10;
            var cond = (ReturnConditionCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Good Condition";
            var condFee = cond == "Poor Condition" ? 10 : (cond == "Damaged" ? 20 : (cond == "Lost" ? 50 : 0));
            ConditionFeeText.Text = $"Condition Fee: ₱{condFee}";
            var total = overdueFee + condFee;
            TotalPaymentTextBox.Text = total.ToString();
        }
    }
}
