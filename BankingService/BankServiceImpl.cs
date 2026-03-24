using System.Collections.Concurrent;
using System.Security.Claims;
using BankingService.Security;
using Contracts;
using CoreWCF;

namespace BankingService;

[ServiceBehavior(IncludeExceptionDetailInFaults = true)]
public class BankServiceImpl : IBankService
{
    private static readonly ConcurrentDictionary<string, BankAccount> _accounts = new(
        new Dictionary<string, BankAccount>
        {
            ["ACC001"] = new() { AccountNumber = "ACC001", Balance = 150_000m, Currency = "RUB", IsBlocked = false, OwnerUsername = "client" },
            ["ACC002"] = new() { AccountNumber = "ACC002", Balance = 320_000m, Currency = "RUB", IsBlocked = false, OwnerUsername = "operator" },
            ["ACC003"] = new() { AccountNumber = "ACC003", Balance = 1_000_000m, Currency = "USD", IsBlocked = false, OwnerUsername = "admin" },
            ["ACC004"] = new() { AccountNumber = "ACC004", Balance = 50_000m, Currency = "EUR", IsBlocked = true, OwnerUsername = "client" },
        });

    private static readonly List<Transaction> _transactions = new()
    {
        new() { Id = 1, FromAccount = "ACC001", ToAccount = "ACC002", Amount = 5000, Timestamp = DateTime.UtcNow.AddDays(-5), Description = "Перевод за услуги" },
        new() { Id = 2, FromAccount = "ACC003", ToAccount = "ACC001", Amount = 15000, Timestamp = DateTime.UtcNow.AddDays(-3), Description = "Возврат средств" },
        new() { Id = 3, FromAccount = "ACC001", ToAccount = "ACC004", Amount = 2000, Timestamp = DateTime.UtcNow.AddDays(-1), Description = "Пополнение EUR счёта" },
        new() { Id = 4, FromAccount = "ACC002", ToAccount = "ACC003", Amount = 100000, Timestamp = DateTime.UtcNow.AddHours(-6), Description = "Крупный перевод" },
    };

    private static readonly List<string> _auditLog = new();

    private static void Audit(string message)
    {
        var entry = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] {message}";
        lock (_auditLog) _auditLog.Add(entry);
        Console.WriteLine($"  AUDIT: {entry}");
    }

    // --- Public method, no auth required ---
    public string GetServiceInfo()
    {
        Audit("Anonymous -> GetServiceInfo()");
        return "Secure Bank Service v2.0 | JWT Auth | Roles: Client, Operator, Administrator";
    }

    // --- Authentication ---
    public AuthToken Authenticate(string username, string password)
    {
        var user = UserStore.Authenticate(username, password);
        if (user == null)
        {
            Audit($"FAILED AUTH: username={username}");
            throw new FaultException("Invalid username or password");
        }

        var token = JwtHelper.GenerateToken(user.Username, user.Roles, TimeSpan.FromHours(2));
        Audit($"{username} [roles={string.Join(",", user.Roles)}] -> Authenticate() OK");

        return new AuthToken
        {
            Token = token,
            Expires = DateTime.UtcNow.AddHours(2),
            Roles = user.Roles
        };
    }

    // --- Refresh token (requires valid token) ---
    public AuthToken RefreshToken(string token)
    {
        var principal = Authorize(token);
        var username = JwtHelper.GetUsername(principal)!;
        var roles = JwtHelper.GetRoles(principal);

        var newToken = JwtHelper.GenerateToken(username, roles, TimeSpan.FromHours(2));
        Audit($"{username} -> RefreshToken()");

        return new AuthToken
        {
            Token = newToken,
            Expires = DateTime.UtcNow.AddHours(2),
            Roles = roles
        };
    }

    // --- Client: view own account ---
    public BankAccount GetMyAccount(string token)
    {
        var principal = Authorize(token);
        var username = JwtHelper.GetUsername(principal)!;

        var account = _accounts.Values.FirstOrDefault(a => a.OwnerUsername == username);
        if (account == null)
            throw new FaultException($"No account found for user {username}");

        Audit($"{username} -> GetMyAccount() => {account.AccountNumber}");
        return account;
    }

    // --- Operator, Administrator: view all accounts ---
    public List<BankAccount> GetAllAccounts(string token)
    {
        var principal = Authorize(token, "Operator", "Administrator");
        var username = JwtHelper.GetUsername(principal)!;

        Audit($"{username} -> GetAllAccounts() => {_accounts.Count} accounts");
        return _accounts.Values.ToList();
    }

    // --- Administrator only: block/unblock ---
    public bool BlockAccount(string token, string accountNumber, bool block)
    {
        var principal = Authorize(token, "Administrator");
        var username = JwtHelper.GetUsername(principal)!;

        if (!_accounts.TryGetValue(accountNumber, out var account))
            throw new FaultException($"Account {accountNumber} not found");

        account.IsBlocked = block;
        Audit($"{username} -> BlockAccount({accountNumber}, block={block})");
        return true;
    }

    // --- Client: view own transactions ---
    public List<Transaction> GetMyTransactions(string token, DateTime from, DateTime to)
    {
        var principal = Authorize(token);
        var username = JwtHelper.GetUsername(principal)!;

        // Find user's accounts
        var myAccounts = _accounts.Values
            .Where(a => a.OwnerUsername == username)
            .Select(a => a.AccountNumber)
            .ToHashSet();

        var transactions = _transactions
            .Where(t => t.Timestamp >= from && t.Timestamp <= to)
            .Where(t => myAccounts.Contains(t.FromAccount) || myAccounts.Contains(t.ToAccount))
            .ToList();

        Audit($"{username} -> GetMyTransactions({from:yyyy-MM-dd}, {to:yyyy-MM-dd}) => {transactions.Count} txns");
        return transactions;
    }

    // --- Authorization helpers ---
    private static ClaimsPrincipal Authorize(string token, params string[] requiredRoles)
    {
        if (string.IsNullOrEmpty(token))
            throw new FaultException("Authentication required. Call Authenticate() first.");

        var principal = JwtHelper.ValidateToken(token);
        if (principal == null)
            throw new FaultException("Invalid or expired token. Please re-authenticate.");

        if (requiredRoles.Length > 0)
        {
            var hasRole = requiredRoles.Any(r => JwtHelper.IsInRole(principal, r));
            if (!hasRole)
            {
                var username = JwtHelper.GetUsername(principal) ?? "unknown";
                var userRoles = string.Join(",", JwtHelper.GetRoles(principal));
                Audit($"ACCESS DENIED: {username} [roles={userRoles}] tried to access method requiring [{string.Join(",", requiredRoles)}]");
                throw new FaultException($"Access denied. Required roles: {string.Join(", ", requiredRoles)}. Your roles: {userRoles}");
            }
        }

        return principal;
    }
}
