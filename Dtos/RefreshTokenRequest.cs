using System.ComponentModel.DataAnnotations;

namespace TeamTasks.Api.Dtos;

public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}