using MailKit.Security;

namespace backend.Configuration;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; } = true;

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 1025;

    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.None;

    public string Username { get; set; } = "";

    public string Password { get; set; } = "";

    public string FromAddress { get; set; } = "alerts@papertrader.local";

    public string FromName { get; set; } = "Paper Trader";
}
