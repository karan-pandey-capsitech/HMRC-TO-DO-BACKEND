namespace TeamTasks.Api.Dtos;

public class TaskQueryRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
     public string SortBy { get; set; } = "title";
    public string SortDir { get; set; } = "asc";
    public string? Search { get; set; }
    public bool? IsCompleted { get; set; }
}