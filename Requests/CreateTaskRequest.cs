using System.ComponentModel.DataAnnotations;

namespace TaskBoard.Api.Requests;

public record CreateTaskRequest(
    [property: Required]
    [property: MaxLength(200)]
    string Title
);
