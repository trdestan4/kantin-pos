using KantinPOS.Domain.Money;
namespace KantinPOS.Domain.Tests;
public sealed class MoneyTests
{
 [Fact] public void Rounds_amount_away_from_zero()=>Assert.Equal(12.35m,new Money(12.345m,"try").Amount);
 [Fact] public void Normalizes_currency()=>Assert.Equal("TRY",new Money(1m," try ").Currency);
 [Theory][InlineData("")][InlineData(" ")] public void Rejects_empty_currency(string c)=>Assert.Throws<ArgumentException>(()=>new Money(1m,c));
 [Fact] public void Rejects_short_currency()=>Assert.Throws<ArgumentException>(()=>new Money(1m,"TR"));
 [Fact] public void Rejects_long_currency()=>Assert.Throws<ArgumentException>(()=>new Money(1m,"TRYX"));
 [Fact] public void Rejects_cross_currency_add()=>Assert.Throws<InvalidOperationException>(()=>new Money(1m,"TRY").Add(new Money(1m,"USD")));
 [Fact] public void Rejects_cross_currency_subtract()=>Assert.Throws<InvalidOperationException>(()=>new Money(1m,"TRY").Subtract(new Money(1m,"USD")));
 [Fact] public void Adds_same_currency()=>Assert.Equal(3m,new Money(1m,"TRY").Add(new Money(2m,"TRY")).Amount);
 [Fact] public void Subtracts_same_currency()=>Assert.Equal(1m,new Money(3m,"TRY").Subtract(new Money(2m,"TRY")).Amount);
}

public sealed class ValueObjectDefaultTests
{
    [Fact] public void Money_is_reference_type_so_default_is_null_and_not_valid_money() => Assert.Null(default(Money));
    [Fact] public void PaymentAttemptId_rejects_empty_guid() => Assert.Throws<ArgumentException>(() => new KantinPOS.Domain.Payments.PaymentAttemptId(Guid.Empty));
    [Fact] public void IdempotencyKey_rejects_empty_value() => Assert.Throws<ArgumentException>(() => new KantinPOS.Domain.Payments.IdempotencyKey(" "));
}
