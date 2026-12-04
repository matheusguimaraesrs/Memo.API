using FluentAssertions;
using Memo.Domain.ValueObjects;
using Xunit;

namespace Memo.Domain.Tests.ValueObjects;

public sealed class CnpjTests
{
    [Theory]
    [InlineData("11222333000181")]
    [InlineData("11.222.333/0001-81")]
    [InlineData("12.ABC.345/01DE-35")]
    [InlineData("12abc34501de35")]
    public void IsValid_AcceptsValidCnpj(string value)
    {
        Cnpj.IsValid(value).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("11222333000182")]
    [InlineData("1122233300018")]
    [InlineData("00000000000000")]
    [InlineData("12ABC34501DE3A")]
    [InlineData("11222333@00181")]
    public void IsValid_RejectsInvalidCnpj(string? value)
    {
        Cnpj.IsValid(value).Should().BeFalse();
    }

    [Fact]
    public void Normalize_RemovesMaskAndUppercases()
    {
        Cnpj.Normalize("12.abc.345/01de-35").Should().Be("12ABC34501DE35");
    }
}
