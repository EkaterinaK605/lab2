namespace StudentDatabaseApp;

public sealed class Student
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public int Physics { get; set; }
    public int Mathematics { get; set; }
    public string BirthDateText => BirthDate.ToString("dd.MM.yyyy");
}
