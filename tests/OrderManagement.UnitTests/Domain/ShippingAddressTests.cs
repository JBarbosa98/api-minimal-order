using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.UnitTests.Domain;

public sealed class ShippingAddressTests
{
    private static OrderManagement.Domain.Common.Result<ShippingAddress> Create(
        string? street = "Rua das Flores",
        string? number = "100",
        string? complement = "Apto 12",
        string? district = "Centro",
        string? city = "São Paulo",
        string? state = "SP",
        string? zipCode = "01001-000") =>
        ShippingAddress.Create(street, number, complement, district, city, state, zipCode);

    [Fact]
    public void Create_ValidAddress_NormalizesZipCodeAndState()
    {
        var result = Create(state: "sp", zipCode: "01001-000");

        Assert.True(result.IsSuccess);
        Assert.Equal("01001000", result.Value.ZipCode);
        Assert.Equal("SP", result.Value.State);
    }

    [Fact]
    public void Create_ZipCodeWithoutHyphen_IsAccepted()
    {
        Assert.Equal("01001000", Create(zipCode: "01001000").Value.ZipCode);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("01001-0000")]
    [InlineData("ABCDE-FGH")]
    public void Create_InvalidZipCode_Fails(string zipCode)
    {
        var result = Create(zipCode: zipCode);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Errors, e => e.Field == "shippingAddress.zipCode");
    }

    [Theory]
    [InlineData("XX")]
    [InlineData("São Paulo")]
    public void Create_UnknownState_Fails(string state)
    {
        var result = Create(state: state);

        Assert.Contains(result.Errors, e => e.Field == "shippingAddress.state");
    }

    [Fact]
    public void Create_ComplementIsOptional()
    {
        var result = Create(complement: null);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Complement);
    }

    [Fact]
    public void Create_MissingRequiredFields_ReportsAllAtOnce()
    {
        var result = Create(street: " ", number: null, district: "", city: null);

        Assert.True(result.IsFailure);
        Assert.Equal<string?>(
            new string?[] { "shippingAddress.street", "shippingAddress.number", "shippingAddress.district", "shippingAddress.city" },
            result.Errors.Select(e => e.Field));
    }

    [Theory]
    [InlineData(201, 20, 100, 100, 100)]
    [InlineData(200, 21, 100, 100, 100)]
    [InlineData(200, 20, 101, 100, 100)]
    [InlineData(200, 20, 100, 101, 100)]
    [InlineData(200, 20, 100, 100, 101)]
    public void Create_FieldsAboveMaxLength_Fail(int street, int number, int complement, int district, int city)
    {
        var result = Create(
            street: new string('a', street),
            number: new string('1', number),
            complement: new string('c', complement),
            district: new string('d', district),
            city: new string('e', city));

        Assert.True(result.IsFailure);
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Create_FieldsAtMaxLength_Succeed()
    {
        var result = Create(
            street: new string('a', 200),
            number: new string('1', 20),
            complement: new string('c', 100),
            district: new string('d', 100),
            city: new string('e', 100));

        Assert.True(result.IsSuccess);
    }
}
