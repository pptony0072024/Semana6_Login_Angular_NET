namespace LoginApp.Api.Models;

public class SessionSettings
{
    public int IdleTimeoutMinutes { get; set; } = 15;
    public string CookieSecurePolicy { get; set; } = "SameAsRequest";
    public string AllowedOrigin { get; set; } = "http://localhost:4200";
    public int MaxFailedAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 2;
}
