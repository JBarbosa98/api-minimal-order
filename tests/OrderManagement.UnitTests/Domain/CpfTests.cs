using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.UnitTests.Domain;

public sealed class CpfTests
{
    [Theory]
    [InlineData("123.456.789-09")]
    [InlineData("12345678909")]
    [InlineData(" 529.982.247-25 ")]
    public void Create_ValidCpf_Succeeds(string input)
    {
        var result = Cpf.Create(input);

        Assert.True(result.IsSuccess);
        Assert.Equal(11, result.Value.Digits.Length);
        Assert.All(result.Value.Digits, c => Assert.True(char.IsDigit(c)));
    }

    [Fact]
    public void Create_NormalizesToDigitsOnly()
    {
        var result = Cpf.Create("123.456.789-09");

        Assert.Equal("12345678909", result.Value.Digits);
    }

    [Theory]
    [InlineData("123.456.789-00")]
    [InlineData("12345678919")]
    public void Create_WrongCheckDigit_Fails(string input)
    {
        Assert.True(Cpf.Create(input).IsFailure);
    }

    [Theory]
    [InlineData("111.111.111-11")]
    [InlineData("00000000000")]
    public void Create_AllDigitsEqual_Fails(string input)
    {
        Assert.True(Cpf.Create(input).IsFailure);
    }

    [Fact]
    public void Masked_ShowsOnlyMiddleDigits()
    {
        var cpf = Cpf.Create("12345678909").Value;

        Assert.Equal("***.456.789-**", cpf.Masked);
    }

    [Theory]
    [InlineData("123.456.789-09", true)]
    [InlineData("12345678909", true)]
    [InlineData("111.111.111-11", true)]
    [InlineData("Maria Silva", false)]
    [InlineData("1234567890", false)]
    [InlineData("sistema-123.456.789-09", false)]
    public void LooksLikeCpf_DetectsElevenDigitsWithOptionalPunctuation(string input, bool expected)
    {
        Assert.Equal(expected, Cpf.LooksLikeCpf(input));
    }
}
