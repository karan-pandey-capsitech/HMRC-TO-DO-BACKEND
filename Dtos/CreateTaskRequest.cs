using System.ComponentModel.DataAnnotations;

namespace TeamTasks.Api.Dtos;

public class CreateTaskRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;
}