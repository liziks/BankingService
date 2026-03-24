using System.Runtime.Serialization;

namespace Contracts;

[DataContract]
public class BankAccount
{
    [DataMember] public string AccountNumber { get; set; } = string.Empty;
    [DataMember] public decimal Balance { get; set; }
    [DataMember] public string Currency { get; set; } = "RUB";
    [DataMember] public bool IsBlocked { get; set; }
    [DataMember] public string OwnerUsername { get; set; } = string.Empty;
}
