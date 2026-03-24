using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;
using BankingService;
using Contracts;

var builder = WebApplication.CreateBuilder(args);

// CoreWCF services
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();

// Kestrel: HTTP (5000) + NetTcp (8090)
builder.WebHost.UseNetTcp(8090);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000);
});

var app = builder.Build();

// CoreWCF endpoints
app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<BankServiceImpl>();

    // HTTP endpoint (BasicHttpBinding) - JWT auth via SOAP parameter
    var httpBinding = new BasicHttpBinding();
    serviceBuilder.AddServiceEndpoint<BankServiceImpl, IBankService>(
        httpBinding,
        "/BankService/http");

    // TCP endpoint (NetTcpBinding) - JWT auth via SOAP parameter
    var tcpBinding = new NetTcpBinding(SecurityMode.None);
    serviceBuilder.AddServiceEndpoint<BankServiceImpl, IBankService>(
        tcpBinding,
        "/BankService/tcp");

    // WSDL metadata
    var smb = app.Services.GetRequiredService<ServiceMetadataBehavior>();
    smb.HttpGetEnabled = true;
});

app.MapGet("/", () => "Secure Banking Service v2.0\n" +
    "HTTP SOAP: http://localhost:5000/BankService/http\n" +
    "TCP  SOAP: net.tcp://localhost:8090/BankService/tcp\n" +
    "WSDL:      http://localhost:5000/BankService/http?wsdl");

Console.WriteLine("=== Secure Banking Service ===");
Console.WriteLine("HTTP endpoint: http://localhost:5000/BankService/http");
Console.WriteLine("TCP endpoint:  net.tcp://localhost:8090/BankService/tcp");
Console.WriteLine("Users: client/client123, operator/oper123, admin/admin123");
Console.WriteLine();

app.Run();
