namespace LoginApp.Api.DTOs;

public class ApiErrorDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int? RemainingAttempts { get; set; }
    public IDictionary<string, string[]>? Errors { get; set; }
}
