using FluentAssertions;
using Memo.Domain.ValueObjects;
using Xunit;

namespace Memo.Domain.Tests.ValueObjects;

public sealed class CellPhoneTests
{
    [Theory]
    [InlineData("21987654321")]
    [InlineData("(21) 98765-4321")]
    public void IsValid_AcceptsCellPhone(string value)
    {
        CellPhone.IsValid(value).Should().BeTrue();
        CellPhone.Normalize(value).Should().Be("21987654321");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2187654321")]
    [InlineData("21887654321")]
    [InlineData("01987654321")]
    [InlineData("219876543210")]
    [InlineData("contato@teste.com")]
    public void IsValid_RejectsInvalidCellPhone(string? value)
    {
        CellPhone.IsValid(value).Should().BeFalse();
    }
}
