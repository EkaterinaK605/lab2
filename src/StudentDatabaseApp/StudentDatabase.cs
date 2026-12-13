using System.Data.SQLite;
using System.IO;

namespace StudentDatabaseApp;

public sealed class StudentDatabase
{
    public string DatabasePath { get; } = Path.Combine(AppContext.BaseDirectory, "students.db");

    public StudentDatabase()
    {
        if (!File.Exists(DatabasePath))
            SQLiteConnection.CreateFile(DatabasePath);
        Initialize();
    }

    private SQLiteConnection OpenConnection()
    {
        SQLiteConnection connection = new($"Data Source={DatabasePath};Version=3;Foreign Keys=True;");
        connection.Open();
        return connection;
    }

    private void Initialize()
    {
        using SQLiteConnection connection = OpenConnection();
        using SQLiteCommand command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Students (
                Id INTEGER PRIMARY KEY,
                FullName TEXT NOT NULL,
                BirthDate TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Grades (
                StudentId INTEGER PRIMARY KEY,
                Physics INTEGER NOT NULL,
                Mathematics INTEGER NOT NULL,
                FOREIGN KEY (StudentId) REFERENCES Students(Id)
                    ON UPDATE CASCADE ON DELETE CASCADE
            );";
        command.ExecuteNonQuery();
    }

    public List<Student> GetAll()
    {
        List<Student> students = new();
        using SQLiteConnection connection = OpenConnection();
        using SQLiteCommand command = connection.CreateCommand();
        command.CommandText = @"
            SELECT s.Id, s.FullName, s.BirthDate, g.Physics, g.Mathematics
            FROM Students AS s
            INNER JOIN Grades AS g ON g.StudentId = s.Id
            ORDER BY s.Id;";
        using SQLiteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            students.Add(new Student
            {
                Id = reader.GetInt32(0),
                FullName = reader.GetString(1),
                BirthDate = DateTime.ParseExact(reader.GetString(2), "yyyy-MM-dd", null),
                Physics = reader.GetInt32(3),
                Mathematics = reader.GetInt32(4)
            });
        }
        return students;
    }

    public void Add(Student student)
    {
        using SQLiteConnection connection = OpenConnection();
        using SQLiteTransaction transaction = connection.BeginTransaction();
        using (SQLiteCommand command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO Students (Id, FullName, BirthDate) VALUES ($id, $name, $birth);";
            BindIdentity(command, student);
            command.ExecuteNonQuery();
        }
        UpsertGrades(connection, transaction, student);
        transaction.Commit();
    }

    public void Update(Student student)
    {
        using SQLiteConnection connection = OpenConnection();
        using SQLiteTransaction transaction = connection.BeginTransaction();
        using (SQLiteCommand command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "UPDATE Students SET FullName = $name, BirthDate = $birth WHERE Id = $id;";
            BindIdentity(command, student);
            if (command.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Студент с таким номером не найден.");
        }
        UpsertGrades(connection, transaction, student);
        transaction.Commit();
    }

    public void Delete(int id)
    {
        using SQLiteConnection connection = OpenConnection();
        using SQLiteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Students WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static void UpsertGrades(SQLiteConnection connection, SQLiteTransaction transaction, Student student)
    {
        using SQLiteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
            INSERT INTO Grades (StudentId, Physics, Mathematics) VALUES ($id, $physics, $math)
            ON CONFLICT(StudentId) DO UPDATE SET Physics = $physics, Mathematics = $math;";
        command.Parameters.AddWithValue("$id", student.Id);
        command.Parameters.AddWithValue("$physics", student.Physics);
        command.Parameters.AddWithValue("$math", student.Mathematics);
        command.ExecuteNonQuery();
    }

    private static void BindIdentity(SQLiteCommand command, Student student)
    {
        command.Parameters.AddWithValue("$id", student.Id);
        command.Parameters.AddWithValue("$name", student.FullName);
        command.Parameters.AddWithValue("$birth", student.BirthDate.ToString("yyyy-MM-dd"));
    }
}
