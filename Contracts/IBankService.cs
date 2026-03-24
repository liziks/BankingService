using System.ServiceModel;

namespace Contracts;

[ServiceContract]
public interface IBankService
{
    [OperationContract]
    string GetServiceInfo();

    [OperationContract]
    AuthToken Authenticate(string username, string password);

    [OperationContract]
    AuthToken RefreshToken(string token);

    [OperationContract]
    BankAccount GetMyAccount(string token);

    [OperationContract]
    List<BankAccount> GetAllAccounts(string token);

    [OperationContract]
    bool BlockAccount(string token, string accountNumber, bool block);

    [OperationContract]
    List<Transaction> GetMyTransactions(string token, DateTime from, DateTime to);
}
