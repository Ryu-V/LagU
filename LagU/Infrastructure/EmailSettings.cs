namespace LagU.Infrastructure;

public class EmailSettings
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";     // keep in user-secrets, never in appsettings.json
    public string FromName { get; set; } = "LagU";
    public string FromAddress { get; set; } = "";
}
