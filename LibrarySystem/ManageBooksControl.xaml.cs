using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LibrarySystem.Models;

namespace LibrarySystem
{
    public partial class ManageBooksControl : UserControl
    {
        private string placeholderText = "Search books by title, author, or ISBN...";

        public ManageBooksControl()
        {
            InitializeComponent();
            this.Loaded += ManageBooksControl_Loaded;
        }

        private void ManageBooksControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (BooksDataGrid != null)
            {
                LoadBooks();
                BooksDataGrid.MouseDoubleClick += BooksDataGrid_MouseDoubleClick;
            }
            DatabaseHelper.DataChanged -= OnDataChanged;
            DatabaseHelper.DataChanged += OnDataChanged;
        }

        private void OnDataChanged()
        {
            Dispatcher.Invoke(() => LoadBooks());
        }

        private void BooksDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (BooksDataGrid.SelectedItem is Book book)
            {
                ShowBookDetails(book);
            }
        }

        private void ShowBookDetails(Book book)
        {
            var detailsWin = new Window
            {
                Title = book.Title,
                Width = 520,
                Height = 380,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize
            };

            var sp = new StackPanel { Margin = new Thickness(16) };
            sp.Children.Add(new TextBlock { Text = book.Title, FontSize = 18, FontWeight = FontWeights.Bold });
            sp.Children.Add(new TextBlock { Text = $"Author: {book.Author}", Margin = new Thickness(0, 8, 0, 0) });
            sp.Children.Add(new TextBlock { Text = $"Category: {book.Category}", Margin = new Thickness(0, 4, 0, 0) });
            sp.Children.Add(new TextBlock { Text = $"Year Published: {book.YearPublished}", Margin = new Thickness(0, 4, 0, 0) });
            sp.Children.Add(new TextBlock { Text = $"ISBN: {book.ISBN}", Margin = new Thickness(0, 4, 0, 0) });
            sp.Children.Add(new TextBlock { Text = $"Available: {book.AvailableCopies}", Margin = new Thickness(0, 4, 0, 0) });
            sp.Children.Add(new TextBlock { Text = "", Margin = new Thickness(0, 8, 0, 0) });
            sp.Children.Add(new TextBlock { Text = book.Description, TextWrapping = TextWrapping.Wrap });

            detailsWin.Content = sp;
            detailsWin.ShowDialog();
        }

        private void LoadBooks()
        {
            try
            {
                if (BooksDataGrid == null) return;

                var books = DatabaseHelper.GetAllBooks()
                    .OrderByDescending(b => b.AddedDate)
                    .ThenByDescending(b => b.Id)
                    .ToList();
                BooksDataGrid.ItemsSource = books;
            }
            catch
            {
                // Silently fail if control is not initialized
            }
        }

        private void SearchTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (SearchTextBox != null && SearchTextBox.Text == placeholderText)
            {
                SearchTextBox.Text = "";
                SearchTextBox.Foreground = new SolidColorBrush(Colors.Black);
            }
        }

        private void SearchTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (SearchTextBox != null && string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                SearchTextBox.Text = placeholderText;
                SearchTextBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#999999"));
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (SearchTextBox == null || BooksDataGrid == null) return;

                var searchText = SearchTextBox.Text?.ToLower() ?? "";

                if (string.IsNullOrWhiteSpace(searchText) || searchText == placeholderText)
                {
                    LoadBooks();
                    return;
                }

                var allBooks = DatabaseHelper.GetAllBooks();
                var filteredBooks = allBooks.Where(book =>
                    (book.Title ?? string.Empty).ToLower().Contains(searchText) ||
                    (book.Author ?? string.Empty).ToLower().Contains(searchText) ||
                    (book.ISBN ?? string.Empty).ToLower().Contains(searchText)
                )
                .OrderByDescending(b => b.AddedDate)
                .ThenByDescending(b => b.Id)
                .ToList();

                BooksDataGrid.ItemsSource = filteredBooks;
            }
            catch
            {
                // Silently fail
            }
        }

        private void AddBookButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var win = new Window
                {
                    Title = "Add New Book",
                    Width = 700,
                    Height = 520,
                    Owner = Window.GetWindow(this),
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    ResizeMode = ResizeMode.NoResize,
                    Content = new AddBookControl()
                };

                if (win.Content is AddBookControl ctrl)
                {
                    ctrl.BookAdded += (s, ev) => LoadBooks();
                }

                win.ShowDialog();

                // After dialog, refresh list
                LoadBooks();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveBookButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BooksDataGrid?.SelectedItem is not Book book)
                {
                    MessageBox.Show("Select a book to remove.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var res = MessageBox.Show($"Remove '{book.Title}' and related records?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (res != MessageBoxResult.Yes) return;

                var ok = DatabaseHelper.DeleteBook(book.Id);
                if (ok)
                {
                    LoadBooks();
                    MessageBox.Show("Book removed.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Failed to remove book.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to remove: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditBookButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BooksDataGrid?.SelectedItem is not Book book)
                {
                    MessageBox.Show("Select a book to edit.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var win = new Window
                {
                    Title = "Edit Book",
                    Width = 520,
                    Height = 520,
                    Owner = Window.GetWindow(this),
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    ResizeMode = ResizeMode.NoResize
                };

                var sp = new StackPanel { Margin = new Thickness(16) };
                var titleTb = new TextBox { Text = book.Title, Height = 30, Margin = new Thickness(0,6,0,12) };
                var authorTb = new TextBox { Text = book.Author, Height = 30, Margin = new Thickness(0,6,0,12) };
                var categoryTb = new TextBox { Text = book.Category, Height = 30, Margin = new Thickness(0,6,0,12) };
                var yearTb = new TextBox { Text = book.YearPublished?.ToString() ?? string.Empty, Height = 30, Margin = new Thickness(0,6,0,12) };
                var isbnTb = new TextBox { Text = book.ISBN, Height = 30, Margin = new Thickness(0,6,0,12) };
                var conditionCb = new ComboBox { Height = 30, Margin = new Thickness(0,6,0,12) };
                conditionCb.Items.Add("Good Condition");
                conditionCb.Items.Add("Poor Condition");
                conditionCb.Items.Add("Damaged");
                conditionCb.Items.Add("Lost");
                conditionCb.SelectedItem = string.IsNullOrWhiteSpace(book.Condition) ? "Good Condition" : book.Condition;

                sp.Children.Add(new TextBlock { Text = "Title" }); sp.Children.Add(titleTb);
                sp.Children.Add(new TextBlock { Text = "Author" }); sp.Children.Add(authorTb);
                sp.Children.Add(new TextBlock { Text = "Category" }); sp.Children.Add(categoryTb);
                sp.Children.Add(new TextBlock { Text = "Year Published" }); sp.Children.Add(yearTb);
                sp.Children.Add(new TextBlock { Text = "ISBN" }); sp.Children.Add(isbnTb);
                sp.Children.Add(new TextBlock { Text = "Condition" }); sp.Children.Add(conditionCb);

                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var saveBtn = new Button { Content = "Save", Width = 90, Height = 32, Margin = new Thickness(0,12,8,0) };
                var cancelBtn = new Button { Content = "Cancel", Width = 90, Height = 32, Margin = new Thickness(0,12,0,0) };
                buttons.Children.Add(saveBtn); buttons.Children.Add(cancelBtn);
                sp.Children.Add(buttons);

                saveBtn.Click += (s, ev) =>
                {
                    var newTitle = titleTb.Text?.Trim() ?? string.Empty;
                    var newAuthor = authorTb.Text?.Trim() ?? string.Empty;
                    var newCategory = categoryTb.Text?.Trim() ?? string.Empty;
                    var newIsbn = isbnTb.Text?.Trim() ?? string.Empty;

                    if (string.IsNullOrWhiteSpace(newTitle) || string.IsNullOrWhiteSpace(newAuthor) || string.IsNullOrWhiteSpace(newIsbn))
                    {
                        MessageBox.Show("Please fill in Title, Author and ISBN.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var allBooks = DatabaseHelper.GetAllBooks();
                    if (allBooks.Any(b => b.Id != book.Id && string.Equals(b.ISBN?.Trim(), newIsbn, StringComparison.OrdinalIgnoreCase)))
                    {
                        MessageBox.Show($"ISBN '{newIsbn}' already exists.", "Duplicate ISBN", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    book.Title = newTitle;
                    book.Author = newAuthor;
                    book.Category = string.IsNullOrWhiteSpace(newCategory) ? book.Category : newCategory;
                    book.ISBN = newIsbn;
                    if (int.TryParse(yearTb.Text, out var yp)) book.YearPublished = yp; else book.YearPublished = null;
                    book.Condition = (conditionCb.SelectedItem?.ToString()) ?? "New";

                    try
                    {
                        if (DatabaseHelper.UpdateBook(book))
                        {
                            MessageBox.Show("Book updated.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadBooks();
                            win.Close();
                        }
                        else
                        {
                            MessageBox.Show("Failed to update book.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Update failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                cancelBtn.Click += (s, ev) => win.Close();
                win.Content = sp;
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to edit: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
