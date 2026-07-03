using System.ComponentModel.DataAnnotations;

namespace TaskBoard.Api.Requests;

public record UpdateTaskRequest(
    [property: Required]
    [property: MaxLength(200)]
    string Title,
    bool IsDone
);
