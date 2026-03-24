using System.ServiceModel;
using Contracts;

Console.WriteLine("=== CLIENT APP (Role: Client) ===");
Console.WriteLine();

var binding = new BasicHttpBinding();
var endpoint = new EndpointAddress("http://localhost:5000/BankService/http");
var factory = new ChannelFactory<IBankService>(binding, endpoint);
var client = factory.CreateChannel();

try
{
    // 1. Public method (no auth)
    Console.WriteLine("--- GetServiceInfo (public, no auth) ---");
    var info = client.GetServiceInfo();
    Console.WriteLine($"  {info}");
    Console.WriteLine();

    // 2. Authenticate as Client
    Console.WriteLine("--- Authenticate (client / client123) ---");
    var authToken = client.Authenticate("client", "client123");
    Console.WriteLine($"  Token received! Expires: {authToken.Expires:HH:mm:ss}");
    Console.WriteLine($"  Roles: {string.Join(", ", authToken.Roles)}");
    var token = authToken.Token;
    Console.WriteLine();

    // 3. Get my account
    Console.WriteLine("--- GetMyAccount ---");
    var account = client.GetMyAccount(token);
    Console.WriteLine($"  Account: {account.AccountNumber}");
    Console.WriteLine($"  Balance: {account.Balance} {account.Currency}");
    Console.WriteLine($"  Blocked: {account.IsBlocked}");
    Console.WriteLine();

    // 4. Get my transactions
    Console.WriteLine("--- GetMyTransactions (last 30 days) ---");
    var txns = client.GetMyTransactions(token, DateTime.UtcNow.AddDays(-30), DateTime.UtcNow);
    Console.WriteLine($"  Found {txns.Count} transactions:");
    foreach (var t in txns)
        Console.WriteLine($"    #{t.Id}: {t.FromAccount} -> {t.ToAccount} | {t.Amount} | {t.Description}");
    Console.WriteLine();

    // 5. Try to access Operator method (should fail)
    Console.WriteLine("--- GetAllAccounts (should FAIL - Client has no access) ---");
    try
    {
        client.GetAllAccounts(token);
    }
    catch (FaultException ex)
    {
        Console.WriteLine($"  ACCESS DENIED (expected): {ex.Message}");
    }
    Console.WriteLine();

    // 6. Try to block account (should fail)
    Console.WriteLine("--- BlockAccount (should FAIL - Client has no access) ---");
    try
    {
        client.BlockAccount(token, "ACC002", true);
    }
    catch (FaultException ex)
    {
        Console.WriteLine($"  ACCESS DENIED (expected): {ex.Message}");
    }
    Console.WriteLine();

    // 7. Refresh token
    Console.WriteLine("--- RefreshToken ---");
    var newToken = client.RefreshToken(token);
    Console.WriteLine($"  New token received! Expires: {newToken.Expires:HH:mm:ss}");

    ((IClientChannel)client).Close();
    factory.Close();
}
catch (Exception ex)
{
    Console.WriteLine($"ERROR: {ex.Message}");
}

Console.WriteLine();
Console.WriteLine("Press any key to exit...");
Console.ReadKey();
