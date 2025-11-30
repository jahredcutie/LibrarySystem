using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
using LibrarySystem.Models;

namespace LibrarySystem
{
    public partial class IssueBookControl : UserControl
    {
        private Student? _typedStudent;
        private Book? _typedBook;
        private bool _studentWarningShown = false;
        public IssueBookControl()
        {
            InitializeComponent();
        }

        private void IssueBookButton_Click(object sender, RoutedEventArgs e)
        {
            string studentIdText = StudentIdTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(studentIdText))
            {
                MessageBox.Show("Please enter a Student ID.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(BookIdTextBox.Text, out int bookId))
            {
                MessageBox.Show("Please enter a valid Book ID.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int days = 3;
            if (!string.IsNullOrWhiteSpace(DaysTextBox.Text) && !int.TryParse(DaysTextBox.Text, out days))
            {
                MessageBox.Show("Please enter a valid number of days.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Verify student exists by StudentId string 
            var student = DatabaseHelper.GetStudentByEmailOrId(studentIdText);
            if (student == null)
            {
                MessageBox.Show("Student not found. Please check the Student ID.", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var activeIssuedCount = DatabaseHelper.GetBorrowRecordsByStudent(student.Id).Count(r => r.Status == "Issued");
            if (activeIssuedCount >= 3)
            {
                MessageBox.Show("This student already has an issued book and must return it before borrowing again.", "Not Allowed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Verify book exists
            var book = DatabaseHelper.GetBookById(bookId);
            if (book == null)
            {
                MessageBox.Show("Book not found.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!IsIssueAllowedByCondition(book.Condition))
            {
                MessageBox.Show($"Cannot issue: book condition is '{book.Condition}'.", "Not Allowed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (book.AvailableCopies <= 0)
            {
                MessageBox.Show("This book is not available.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Use the student's database ID (not the StudentId string) for IssueBook
            if (DatabaseHelper.IssueBook(student.Id, bookId, days))
            {
                MessageBox.Show($"Book '{book.Title}' issued to {student.FullName} successfully!", "Success",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                ClearButton_Click(sender, e);
            }
            else
            {
                MessageBox.Show("Failed to issue book. Please try again.", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            StudentIdTextBox.Clear();
            BookIdTextBox.Clear();
            DaysTextBox.Text = "";
            StudentInfoNameText.Text = string.Empty;
            StudentInfoEmailText.Text = string.Empty;
            BookInfoText.Text = string.Empty;
            BookConditionText.Text = string.Empty;
            IssueBookButton.IsEnabled = false;
            _studentWarningShown = false;
        }

        private void StudentIdTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var txt = StudentIdTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(txt))
            {
                StudentInfoNameText.Text = string.Empty;
                StudentInfoEmailText.Text = string.Empty;
                _typedStudent = null;
                _studentWarningShown = false;
                UpdateIssueButtonState();
                return;
            }

            _typedStudent = DatabaseHelper.GetStudentByEmailOrId(txt);
            if (_typedStudent != null)
            {
                StudentInfoNameText.Text = $"{_typedStudent.FullName} • {_typedStudent.Email}";
                StudentInfoNameText.Foreground = Brushes.Black;

                var activeCount = DatabaseHelper.GetBorrowRecordsByStudent(_typedStudent.Id).Count(r => r.Status == "Issued");
                if (activeCount >= 3 && !_studentWarningShown)
                {
                    _studentWarningShown = true;
                    MessageBox.Show("This student already has an 3 issued books and must return at least 1 before borrowing again.", "Not Allowed", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                StudentInfoNameText.Text = string.Empty;
                StudentInfoEmailText.Text = string.Empty;
                _studentWarningShown = false;
            }
            UpdateIssueButtonState();
        }

        private void BookIdTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(BookIdTextBox.Text.Trim(), out var id))
            {
                _typedBook = DatabaseHelper.GetBookById(id);
                if (_typedBook != null)
                {
                    BookInfoText.Text = $"{_typedBook.Title} • {_typedBook.Author} • {_typedBook.YearPublished?.ToString() ?? "No year"} • ISBN {_typedBook.ISBN}";
                    BookConditionText.Text = _typedBook.Condition ?? "New";
                    BookConditionText.Foreground = new SolidColorBrush(GetColorForCondition(_typedBook.Condition ?? "New"));
                }
                else
                {
                    BookInfoText.Text = string.Empty;
                    BookConditionText.Text = string.Empty;
                }
            }
            else
            {
                _typedBook = null;
                BookInfoText.Text = string.Empty;
                BookConditionText.Text = string.Empty;
            }
            UpdateIssueButtonState();
        }

        private void UpdateIssueButtonState()
        {
            var allowed = _typedBook != null && IsIssueAllowedByCondition(_typedBook.Condition ?? "New");
            var canBorrow = _typedStudent != null && DatabaseHelper.GetBorrowRecordsByStudent(_typedStudent.Id).Count(r => r.Status == "Issued") < 4;
            IssueBookButton.IsEnabled = allowed && canBorrow;
        }

        private static bool IsIssueAllowedByCondition(string condition)
        {
            var c = (condition ?? "New").Trim().ToLower();
            return c == "new" || c == "good condition" || c == "poor condition";
        }

        private static Color GetColorForCondition(string condition)
        {
            var c = (condition ?? "New").Trim().ToLower();
            return c switch
            {
                "new" => (Color)ColorConverter.ConvertFromString("#22C55E"),
                "good condition" => (Color)ColorConverter.ConvertFromString("#2563EB"),
                "poor condition" => (Color)ColorConverter.ConvertFromString("#FB923C"),
                "damaged" => (Color)ColorConverter.ConvertFromString("#EF4444"),
                "lost" => (Color)ColorConverter.ConvertFromString("#9CA3AF"),
                _ => Colors.Black
            };
        }
    }
}
