using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.UnitTests.Domain;

public sealed class ResponsibleTests
{
    [Fact]
    public void Create_Text_IsTrimmed()
    {
        var result = Responsible.Create("  sistema-pagamentos  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("sistema-pagamentos", result.Value.Value);
        Assert.False(result.Value.IsCpf);
        Assert.Equal("sistema-pagamentos", result.Value.DisplayValue);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Empty_Fails(string? input)
    {
        var result = Responsible.Create(input);

        Assert.True(result.IsFailure);
        Assert.Equal("O responsável é obrigatório.", result.Error.Message);
    }

    [Fact]
    public void Create_MaxLength_Succeeds()
    {
        Assert.True(Responsible.Create(new string('a', Responsible.MaxLength)).IsSuccess);
    }

    [Fact]
    public void Create_AboveMaxLength_Fails()
    {
        var result = Responsible.Create(new string('a', Responsible.MaxLength + 1));

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Create_ValidCpf_StoresDigitsAndMasksDisplay()
    {
        var result = Responsible.Create("123.456.789-09");

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsCpf);
        Assert.Equal("12345678909", result.Value.Value);
        Assert.Equal("***.456.789-**", result.Value.DisplayValue);
    }

    [Fact]
    public void Create_InvalidCpf_Fails()
    {
        var result = Responsible.Create("111.111.111-11");

        Assert.True(result.IsFailure);
        Assert.Equal("O CPF informado como responsável é inválido.", result.Error.Message);
    }

    [Fact]
    public void FromStored_RecognizesCpfDigits()
    {
        var responsible = Responsible.FromStored("12345678909");

        Assert.True(responsible.IsCpf);
        Assert.Equal("***.456.789-**", responsible.DisplayValue);
    }

    [Fact]
    public void FromStored_KeepsText()
    {
        var responsible = Responsible.FromStored("Web");

        Assert.False(responsible.IsCpf);
        Assert.Equal("Web", responsible.DisplayValue);
    }
}
