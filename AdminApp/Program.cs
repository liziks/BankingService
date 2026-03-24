using System.Diagnostics;
using System.ServiceModel;
using Contracts;

Console.WriteLine("=== ADMIN APP (Role: Administrator) ===");
Console.WriteLine();

// Local admin action journal
var journal = new List<string>();
void Log(string msg)
{
    var entry = $"[{DateTime.Now:HH:mm:ss}] {msg}";
    journal.Add(entry);
    Console.WriteLine($"  {entry}");
}

// --- HTTP connection ---
Console.WriteLine(">>> Connecting via HTTP...");
var httpBinding = new BasicHttpBinding();
var httpEndpoint = new EndpointAddress("http://localhost:5000/BankService/http");
var httpFactory = new ChannelFactory<IBankService>(httpBinding, httpEndpoint);
var httpClient = httpFactory.CreateChannel();

// --- TCP connection ---
Console.WriteLine(">>> Connecting via TCP...");
var tcpBinding = new NetTcpBinding(SecurityMode.None);
var tcpEndpoint = new EndpointAddress("net.tcp://localhost:8090/BankService/tcp");
var tcpFactory = new ChannelFactory<IBankService>(tcpBinding, tcpEndpoint);
var tcpClient = tcpFactory.CreateChannel();

try
{
    // 1. Authenticate via HTTP
    Console.WriteLine();
    Console.WriteLine("--- Authenticate via HTTP (admin / admin123) ---");
    var authToken = httpClient.Authenticate("admin", "admin123");
    var token = authToken.Token;
    Log($"Authenticated OK. Roles: {string.Join(", ", authToken.Roles)}");
    Console.WriteLine();

    // 2. Get all accounts via HTTP
    Console.WriteLine("--- GetAllAccounts via HTTP ---");
    var accounts = httpClient.GetAllAccounts(token);
    Log($"Retrieved {accounts.Count} accounts via HTTP");
    foreach (var a in accounts)
        Console.WriteLine($"    {a.AccountNumber} | {a.Balance,12} {a.Currency} | Owner: {a.OwnerUsername} | Blocked: {a.IsBlocked}");
    Console.WriteLine();

    // 3. Block account ACC001 via HTTP
    Console.WriteLine("--- BlockAccount ACC001 (block=true) via HTTP ---");
    httpClient.BlockAccount(token, "ACC001", true);
    Log("BLOCKED ACC001 via HTTP");
    Console.WriteLine();

    // 4. Verify block via TCP
    Console.WriteLine("--- GetAllAccounts via TCP (verify block) ---");
    var accountsTcp = tcpClient.GetAllAccounts(token);
    Log($"Retrieved {accountsTcp.Count} accounts via TCP");
    var acc001 = accountsTcp.First(a => a.AccountNumber == "ACC001");
    Console.WriteLine($"    ACC001 Blocked = {acc001.IsBlocked} (expected: True)");
    Console.WriteLine();

    // 5. Unblock account via TCP
    Console.WriteLine("--- UnblockAccount ACC001 (block=false) via TCP ---");
    tcpClient.BlockAccount(token, "ACC001", false);
    Log("UNBLOCKED ACC001 via TCP");
    Console.WriteLine();

    // 6. Unblock ACC004 (initially blocked)
    Console.WriteLine("--- UnblockAccount ACC004 via HTTP ---");
    httpClient.BlockAccount(token, "ACC004", false);
    Log("UNBLOCKED ACC004 via HTTP");
    Console.WriteLine();

    // 7. Performance comparison: HTTP vs TCP
    Console.WriteLine("=== PERFORMANCE COMPARISON: HTTP vs TCP ===");
    const int iterations = 50;

    var sw1 = Stopwatch.StartNew();
    for (int i = 0; i < iterations; i++)
        httpClient.GetServiceInfo();
    sw1.Stop();
    Log($"HTTP: {iterations} calls in {sw1.ElapsedMilliseconds} ms ({sw1.ElapsedMilliseconds / (double)iterations:F1} ms/call)");

    var sw2 = Stopwatch.StartNew();
    for (int i = 0; i < iterations; i++)
        tcpClient.GetServiceInfo();
    sw2.Stop();
    Log($"TCP:  {iterations} calls in {sw2.ElapsedMilliseconds} ms ({sw2.ElapsedMilliseconds / (double)iterations:F1} ms/call)");
    Console.WriteLine();

    // 8. Refresh token
    Console.WriteLine("--- RefreshToken via TCP ---");
    var newToken = tcpClient.RefreshToken(token);
    Log($"Token refreshed, expires: {newToken.Expires:HH:mm:ss}");

    ((IClientChannel)httpClient).Close();
    httpFactory.Close();
    ((IClientChannel)tcpClient).Close();
    tcpFactory.Close();
}
catch (Exception ex)
{
    Console.WriteLine($"ERROR: {ex.Message}");
}

// Print admin journal
Console.WriteLine();
Console.WriteLine("=== ADMIN ACTION JOURNAL ===");
foreach (var entry in journal)
    Console.WriteLine($"  {entry}");

Console.WriteLine();
Console.WriteLine("Press any key to exit...");
Console.ReadKey();
