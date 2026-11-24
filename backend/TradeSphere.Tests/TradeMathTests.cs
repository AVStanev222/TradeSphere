using System.ComponentModel.DataAnnotations;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using TradeSphere.Api.Services;
using Xunit;
namespace TradeSphere.Tests;

public class TradeMathTests
{
    [Fact]
    public void BuyReducesCashAndUsesWeightedCost()
    {
        var r = TradeMath.Calculate(TradeType.Buy, 1000, 2, 100, 150, 2);
        Assert.Equal(700m, r.Balance); Assert.Equal(4m, r.Quantity); Assert.Equal(125m, r.AveragePrice);
    }
    [Fact]
    public void SellIncreasesCashAndKeepsRemainingCostBasis()
    {
        var r = TradeMath.Calculate(TradeType.Sell, 100, 4, 125, 150, 1.5m);
        Assert.Equal(325m, r.Balance); Assert.Equal(2.5m, r.Quantity); Assert.Equal(125m, r.AveragePrice);
    }
    [Fact]
    public void SellingEntirePositionClearsCostBasis()
    {
        var r = TradeMath.Calculate(TradeType.Sell, 0, 2, 100, 120, 2);
        Assert.Equal(0m, r.Quantity); Assert.Equal(0m, r.AveragePrice); Assert.Equal(240m, r.Balance);
    }
    [Fact] public void InsufficientFundsAreRejected() => Assert.Throws<BusinessException>(() => TradeMath.Calculate(TradeType.Buy, 99, 0, 0, 100, 1));
    [Fact] public void OversellingIsRejected() => Assert.Throws<BusinessException>(() => TradeMath.Calculate(TradeType.Sell, 0, 1, 100, 100, 1.01m));
    [Fact] public void SellingWithoutHoldingIsRejected() => Assert.Throws<BusinessException>(() => TradeMath.Calculate(TradeType.Sell, 100, 0, 0, 100, 1));
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.123456789")]
    [InlineData("1000000001")]
    public void InvalidQuantitiesAreRejected(string input) => Assert.Throws<BusinessException>(() => TradeMath.Calculate(TradeType.Buy, 10000, 0, 0, 1, decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture)));
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidPricesAreRejected(int price) => Assert.Throws<BusinessException>(() => TradeMath.Calculate(TradeType.Buy, 10000, 0, 0, price, 1));
    [Fact] public void SubPrecisionTradesAreRejected() => Assert.Throws<BusinessException>(() => TradeMath.Calculate(TradeType.Buy, 100, 0, 0, .0001m, .00000001m));
    [Fact]
    public void MoneyRoundsAwayFromZeroToFourDecimals()
    {
        var r = TradeMath.Calculate(TradeType.Buy, 1, 0, 0, 1, .12345m);
        Assert.Equal(.1235m, r.Total); Assert.Equal(.8765m, r.Balance);
    }
    [Fact] public void ExactBalanceMayBeSpent() => Assert.Equal(0, TradeMath.Calculate(TradeType.Buy, 100, 0, 0, 100, 1).Balance);
    [Fact]
    public void FractionalRoundTripConservesCashAtTheSamePrice()
    {
        var buy = TradeMath.Calculate(TradeType.Buy, 10000, 0, 0, 97425.8m, .01234567m);
        var sell = TradeMath.Calculate(TradeType.Sell, buy.Balance, buy.Quantity, buy.AveragePrice, 97425.8m, buy.Quantity);
        Assert.Equal(10000m, sell.Balance);
    }
    [Fact] public void InvalidTradeTypeIsRejected() => Assert.Throws<BusinessException>(() => TradeMath.Calculate((TradeType)100, 100, 1, 1, 1, 1));
    [Fact]
    public void ValidationRejectsMoreThanEightQuantityDecimals()
    {
        var request = new TradeRequest { AssetId = 1, Quantity = .123456789m, Type = TradeType.Buy };
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request), errors, true));
        Assert.Contains(errors, e => e.MemberNames.Contains("Quantity"));
    }
}
