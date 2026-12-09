using FinanceProcessor.Application.Mappings;
using DomainStatus = FinanceProcessor.Domain.Enums.FileUploadStatus;
using DomainType = FinanceProcessor.Domain.Enums.TransactionType;

namespace FinanceProcessor.Tests.Unit;

/// <summary>The public contract must keep a value for every value of the domain, under the same name.</summary>
[Trait("Category", "Unit")]
public sealed class MappingTests
{
    public static TheoryData<DomainType> TransactionTypes => new(Enum.GetValues<DomainType>());

    public static TheoryData<DomainStatus> Statuses => new(Enum.GetValues<DomainStatus>());

    [Theory]
    [MemberData(nameof(TransactionTypes))]
    public void EveryTransactionType_HasAContractValueWithTheSameName(DomainType type)
    {
        Assert.Equal(type.ToString(), type.ToContract().ToString());
    }

    [Theory]
    [MemberData(nameof(Statuses))]
    public void EveryFileUploadStatus_HasAContractValueWithTheSameName(DomainStatus status)
    {
        Assert.Equal(status.ToString(), status.ToContract().ToString());
    }
}
