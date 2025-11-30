using System;
using System.Windows;
using System.Windows.Controls;
using LibrarySystem.Models;

namespace LibrarySystem
{
    public partial class ResetStudentPasswordControl : UserControl
    {
        private Student? selectedStudent;

        public ResetStudentPasswordControl()
        {
            InitializeComponent();
            NewPasswordBox.PasswordChanged += NewPasswordBox_PasswordChanged;
            ConfirmPasswordBox.PasswordChanged += ConfirmPasswordBox_PasswordChanged;
            NewPasswordText.TextChanged += NewPasswordText_TextChanged;
            ConfirmPasswordText.TextChanged += ConfirmPasswordText_TextChanged;
        }

        private void FindButton_Click(object sender, RoutedEventArgs e)
        {
            var query = SearchBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(query))
            {
                MessageBox.Show("Please enter email or student ID.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            selectedStudent = DatabaseHelper.GetStudentByEmailOrId(query);
            if (selectedStudent == null)
            {
                StudentInfoText.Text = "Student not found";
                MessageBox.Show("Student not found.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            StudentInfoText.Text = $"{selectedStudent.FullName} ({selectedStudent.StudentId}) - {selectedStudent.Email}";
        }

        private void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedStudent == null)
            {
                MessageBox.Show("Please find the student first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var np = NewPasswordBox.Visibility == Visibility.Visible ? NewPasswordBox.Password : NewPasswordText.Text;
            var cp = ConfirmPasswordBox.Visibility == Visibility.Visible ? ConfirmPasswordBox.Password : ConfirmPasswordText.Text;
            if (string.IsNullOrWhiteSpace(np) || np.Length < 6)
            {
                MessageBox.Show("Please enter a new password of at least 6 characters.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (np != cp)
            {
                MessageBox.Show("Passwords do not match.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DatabaseHelper.UpdateStudentPassword(selectedStudent.Id, np))
            {
                MessageBox.Show("Password updated successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                // Clear fields
                SearchBox.Text = string.Empty;
                StudentInfoText.Text = "Not selected";
                NewPasswordBox.Password = string.Empty;
                ConfirmPasswordBox.Password = string.Empty;
                NewPasswordText.Text = string.Empty;
                ConfirmPasswordText.Text = string.Empty;
                selectedStudent = null;
            }
            else
            {
                MessageBox.Show("Failed to update password.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowPasswordCheck_Checked(object sender, RoutedEventArgs e)
        {
            NewPasswordText.Text = NewPasswordBox.Password;
            ConfirmPasswordText.Text = ConfirmPasswordBox.Password;

            NewPasswordText.Visibility = Visibility.Visible;
            ConfirmPasswordText.Visibility = Visibility.Visible;
            NewPasswordBox.Visibility = Visibility.Collapsed;
            ConfirmPasswordBox.Visibility = Visibility.Collapsed;
        }

        private void ShowPasswordCheck_Unchecked(object sender, RoutedEventArgs e)
        {
            NewPasswordBox.Password = NewPasswordText.Text;
            ConfirmPasswordBox.Password = ConfirmPasswordText.Text;

            NewPasswordText.Visibility = Visibility.Collapsed;
            ConfirmPasswordText.Visibility = Visibility.Collapsed;
            NewPasswordBox.Visibility = Visibility.Visible;
            ConfirmPasswordBox.Visibility = Visibility.Visible;
        }

        private void NewPasswordBox_PasswordChanged(object? sender, RoutedEventArgs e)
        {
            if (NewPasswordText.Visibility == Visibility.Visible)
            {
                NewPasswordText.Text = NewPasswordBox.Password;
            }
        }

        private void ConfirmPasswordBox_PasswordChanged(object? sender, RoutedEventArgs e)
        {
            if (ConfirmPasswordText.Visibility == Visibility.Visible)
            {
                ConfirmPasswordText.Text = ConfirmPasswordBox.Password;
            }
        }

        private void NewPasswordText_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (NewPasswordBox.Visibility == Visibility.Visible)
            {
                NewPasswordBox.Password = NewPasswordText.Text;
            }
        }

        private void ConfirmPasswordText_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ConfirmPasswordBox.Visibility == Visibility.Visible)
            {
                ConfirmPasswordBox.Password = ConfirmPasswordText.Text;
            }
        }
    }
}
