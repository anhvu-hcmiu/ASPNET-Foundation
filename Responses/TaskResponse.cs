namespace TaskBoard.Api.Responses;

public record TaskResponse(
    int Id,
    string Title,
    bool IsDone,
    DateTime? DueDate
);
