using System.ServiceModel;
using Contracts;

Console.WriteLine("=== OPERATOR APP (Role: Operator) ===");
Console.WriteLine();

var binding = new BasicHttpBinding();
var endpoint = new EndpointAddress("http://localhost:5000/BankService/http");
var factory = new ChannelFactory<IBankService>(binding, endpoint);
var client = factory.CreateChannel();

try
{
    // 1. Authenticate as Operator
    Console.WriteLine("--- Authenticate (operator / oper123) ---");
    var authToken = client.Authenticate("operator", "oper123");
    Console.WriteLine($"  Token received! Roles: {string.Join(", ", authToken.Roles)}");
    var token = authToken.Token;
    Console.WriteLine();

    // 2. Get all accounts (Operator CAN do this)
    Console.WriteLine("--- GetAllAccounts (Operator has access) ---");
    var accounts = client.GetAllAccounts(token);
    Console.WriteLine($"  Total accounts: {accounts.Count}");
    foreach (var a in accounts)
        Console.WriteLine($"    {a.AccountNumber} | {a.Balance,12} {a.Currency} | Owner: {a.OwnerUsername} | Blocked: {a.IsBlocked}");
    Console.WriteLine();

    // 3. Get own account
    Console.WriteLine("--- GetMyAccount ---");
    var myAcc = client.GetMyAccount(token);
    Console.WriteLine($"  My account: {myAcc.AccountNumber}, Balance: {myAcc.Balance} {myAcc.Currency}");
    Console.WriteLine();

    // 4. Get own transactions
    Console.WriteLine("--- GetMyTransactions (last 30 days) ---");
    var txns = client.GetMyTransactions(token, DateTime.UtcNow.AddDays(-30), DateTime.UtcNow);
    Console.WriteLine($"  Found {txns.Count} transactions:");
    foreach (var t in txns)
        Console.WriteLine($"    #{t.Id}: {t.FromAccount} -> {t.ToAccount} | {t.Amount} | {t.Description}");
    Console.WriteLine();

    // 5. Try to block account (Operator CANNOT do this)
    Console.WriteLine("--- BlockAccount (should FAIL - Operator has no access) ---");
    try
    {
        client.BlockAccount(token, "ACC001", true);
    }
    catch (FaultException ex)
    {
        Console.WriteLine($"  ACCESS DENIED (expected): {ex.Message}");
    }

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
