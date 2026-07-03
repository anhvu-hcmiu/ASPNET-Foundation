namespace TaskBoard.Api.Models;

public class TodoTask
{
    public TodoTask()
    {
    }

    public TodoTask(int id, string title, bool isDone)
    {
        Id = id;
        Title = title;
        IsDone = isDone;
    }

    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsDone { get; set; }

    public DateTime? DueDate { get; set; }

}
