using System.Data.SQLite;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace StudentDatabaseApp;

public partial class MainWindow : Window
{
    private StudentDatabase? _database;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _database = new StudentDatabase();
            RefreshStudents();
        }
        catch (Exception ex) when (ex is SQLiteException or IOException)
        {
            ShowError(ex, "Инициализация базы данных");
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadStudent(out Student? student) || _database is null)
            return;
        try
        {
            _database.Add(student!);
            RefreshStudents();
            StatusText.Text = $"Добавлен студент № {student!.Id}.";
        }
        catch (Exception ex) when (ex is SQLiteException or InvalidOperationException)
        {
            ShowError(ex, "Добавление. Проверьте уникальность номера");
        }
    }

    private void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadStudent(out Student? student) || _database is null)
            return;
        try
        {
            _database.Update(student!);
            RefreshStudents();
            StatusText.Text = $"Изменения студента № {student!.Id} сохранены.";
        }
        catch (Exception ex) when (ex is SQLiteException or InvalidOperationException)
        {
            ShowError(ex, "Редактирование");
        }
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (StudentsGrid.SelectedItem is not Student student || _database is null)
        {
            MessageBox.Show("Выберите строку для удаления.", "Удаление",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Удалить студента «{student.FullName}»?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        try
        {
            _database.Delete(student.Id);
            RefreshStudents();
            StatusText.Text = $"Студент № {student.Id} удалён из обеих таблиц.";
        }
        catch (SQLiteException ex)
        {
            ShowError(ex, "Удаление");
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshStudents();
    }

    private void StudentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (StudentsGrid.SelectedItem is not Student student)
            return;
        IdBox.Text = student.Id.ToString();
        FullNameBox.Text = student.FullName;
        BirthDatePicker.SelectedDate = student.BirthDate;
        PhysicsBox.Text = student.Physics.ToString();
        MathBox.Text = student.Mathematics.ToString();
    }

    private bool TryReadStudent(out Student? student)
    {
        student = null;
        if (!int.TryParse(IdBox.Text, out int id) || id <= 0 ||
            string.IsNullOrWhiteSpace(FullNameBox.Text) || BirthDatePicker.SelectedDate is null ||
            !int.TryParse(PhysicsBox.Text, out int physics) ||
            !int.TryParse(MathBox.Text, out int mathematics))
        {
            MessageBox.Show("Заполните все поля. Номер и оценки должны быть целыми числами.",
                "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }
        if (physics is < 0 or > 100 || mathematics is < 0 or > 100 || BirthDatePicker.SelectedDate > DateTime.Today)
        {
            MessageBox.Show("Оценки должны быть в диапазоне 0–100, а дата рождения — не в будущем.",
                "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }
        student = new Student
        {
            Id = id,
            FullName = FullNameBox.Text.Trim(),
            BirthDate = BirthDatePicker.SelectedDate.Value,
            Physics = physics,
            Mathematics = mathematics
        };
        return true;
    }

    private void RefreshStudents()
    {
        if (_database is null)
            return;
        try
        {
            List<Student> students = _database.GetAll();
            StudentsGrid.ItemsSource = students;
            StatusText.Text = $"Записей: {students.Count}. Файл БД: {_database.DatabasePath}";
        }
        catch (SQLiteException ex)
        {
            ShowError(ex, "Чтение базы данных");
        }
    }

    private void ShowError(Exception ex, string operation)
    {
        StatusText.Text = $"{operation}: {ex.Message}";
        MessageBox.Show(ex.Message, operation, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
