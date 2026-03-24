namespace BankingService.Security;

public record UserRecord(string Username, string Password, string[] Roles, string AccountNumber);

public static class UserStore
{
    public static readonly Dictionary<string, UserRecord> Users = new()
    {
        ["client"] = new("client", "client123", new[] { "Client" }, "ACC001"),
        ["operator"] = new("operator", "oper123", new[] { "Operator" }, "ACC002"),
        ["admin"] = new("admin", "admin123", new[] { "Administrator" }, "ACC003"),
    };

    public static UserRecord? Authenticate(string username, string password)
    {
        if (Users.TryGetValue(username, out var user) && user.Password == password)
            return user;
        return null;
    }
}
