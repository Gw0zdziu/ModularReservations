using ModularReservations.Payments.Domain.Aggregates;
using ModularReservations.Payments.Domain.Events.Payments;
using ModularReservations.Payments.Domain.Exceptions;
using ModularReservations.Payments.Domain.Statuses;

namespace ModularReservations.Payments.Domain.Tests.Aggregates;

public class PaymentTests
{
    private static readonly DateTime Created = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Created.AddMinutes(5);
    private static readonly Guid ReservationId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static Payment NewPayment(
        string paymentMethod = "card",
        decimal amount = 25m,
        DateTime? createdDate = null,
        Guid? reservationId = null,
        string currency = "PLN",
        Guid? userId = null)
        => Payment.Create(paymentMethod, amount, createdDate ?? Created, reservationId ?? ReservationId, currency, userId ?? UserId);

    private static Payment InStatus(PaymentStatus status)
    {
        var payment = NewPayment();
        switch (status)
        {
            case PaymentStatus.Declined:
                payment.DeclinePayment();
                break;
            case PaymentStatus.Completed:
                payment.CompletePayment(Later);
                break;
            case PaymentStatus.Refunded:
                payment.CompletePayment(Later);
                payment.RefundPayment();
                break;
        }
        return payment;
    }

    [Fact]
    public void Create_ValidData_SetsStateAndInitiatedStatus()
    {
        var payment = NewPayment();

        Assert.NotEqual(Guid.Empty, payment.Id);
        Assert.Equal("card", payment.PaymentMethod);
        Assert.Equal(25m, payment.Amount);
        Assert.Equal(Created, payment.CreatedDate);
        Assert.Equal(ReservationId, payment.ReservationId);
        Assert.Equal("PLN", payment.Currency);
        Assert.Equal(UserId, payment.UserId);
        Assert.Null(payment.PaymentDate);
        Assert.Equal(PaymentStatus.Initiated, payment.Status);
    }

    [Fact]
    public void Create_ValidData_AddsPaymentInitiatedEvent()
    {
        var payment = NewPayment();

        var @event = Assert.IsType<PaymentInitiatedEvent>(Assert.Single(payment.Events));
        Assert.Equal(new PaymentInitiatedEvent(payment.Id, "card", 25m, Created, ReservationId, "PLN", UserId), @event);
    }

    [Fact]
    public void Create_EmptyReservationId_ThrowsEmptyReservationIdException()
        => Assert.Throws<EmptyReservationIdException>(() => NewPayment(reservationId: Guid.Empty));

    [Fact]
    public void Create_EmptyUserId_ThrowsEmptyUserIdException()
        => Assert.Throws<EmptyUserIdException>(() => NewPayment(userId: Guid.Empty));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NonPositiveAmount_ThrowsAmountMustBePositiveException(int amount)
        => Assert.Throws<AmountMustBePositiveException>(() => NewPayment(amount: amount));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankCurrency_ThrowsCurrencyRequiredException(string? currency)
        => Assert.Throws<CurrencyRequiredException>(() => NewPayment(currency: currency!));

    [Theory]
    [InlineData("pln")]
    [InlineData("PL")]
    [InlineData("PLNN")]
    [InlineData("P1N")]
    public void Create_BadCurrencyFormat_ThrowsInvalidCurrencyFormatException(string currency)
        => Assert.Throws<InvalidCurrencyFormatException>(() => NewPayment(currency: currency));

    [Fact]
    public void Create_DefaultCreatedDate_ThrowsCreatedDateRequiredException()
        => Assert.Throws<CreatedDateRequiredException>(() => NewPayment(createdDate: default(DateTime)));

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_NonUtcCreatedDate_ThrowsCreatedDateNotUtcException(DateTimeKind kind)
        => Assert.Throws<CreatedDateNotUtcException>(() => NewPayment(createdDate: new DateTime(2026, 1, 10, 12, 0, 0, kind)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankPaymentMethod_ThrowsPaymentMethodRequiredException(string? method)
        => Assert.Throws<PaymentMethodRequiredException>(() => NewPayment(paymentMethod: method!));

    [Fact]
    public void CompletePayment_Initiated_SetsCompletedStatusAndPaymentDate()
    {
        var payment = NewPayment();

        payment.CompletePayment(Later);

        Assert.Equal(PaymentStatus.Completed, payment.Status);
        Assert.Equal(Later, payment.PaymentDate);
    }

    [Fact]
    public void CompletePayment_Initiated_AddsPaymentCompletedEvent()
    {
        var payment = NewPayment();

        payment.CompletePayment(Later);

        Assert.Equal(2, payment.Events.Count);
        var @event = Assert.IsType<PaymentCompletedEvent>(payment.Events.Last());
        Assert.Equal(ReservationId, @event.ReservationId);
    }

    [Fact]
    public void CompletePayment_DefaultNow_ThrowsPaymentDateRequiredException()
        => Assert.Throws<PaymentDateRequiredException>(() => NewPayment().CompletePayment(default));

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void CompletePayment_NonUtcNow_ThrowsPaymentDateNotUtcException(DateTimeKind kind)
        => Assert.Throws<PaymentDateNotUtcException>(() => NewPayment().CompletePayment(new DateTime(2026, 1, 10, 12, 5, 0, kind)));

    [Fact]
    public void CompletePayment_NowEqualToCreatedDate_ThrowsPaymentDateBeforeCreatedDateException()
        => Assert.Throws<PaymentDateBeforeCreatedDateException>(() => NewPayment().CompletePayment(Created));

    [Fact]
    public void CompletePayment_NowBeforeCreatedDate_ThrowsPaymentDateBeforeCreatedDateException()
        => Assert.Throws<PaymentDateBeforeCreatedDateException>(() => NewPayment().CompletePayment(Created.AddMinutes(-1)));

    [Fact]
    public void CompletePayment_InvalidDate_LeavesStateUnchanged()
    {
        var payment = NewPayment();

        Assert.Throws<PaymentDateBeforeCreatedDateException>(() => payment.CompletePayment(Created));

        Assert.Equal(PaymentStatus.Initiated, payment.Status);
        Assert.Null(payment.PaymentDate);
        Assert.Single(payment.Events);
    }

    [Theory]
    [InlineData(PaymentStatus.Declined)]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Refunded)]
    public void CompletePayment_StatusOtherThanInitiated_ThrowsInvalidPaymentStatusException(PaymentStatus status)
        => Assert.Throws<InvalidPaymentStatusException>(() => InStatus(status).CompletePayment(Later.AddMinutes(1)));

    [Fact]
    public void DeclinePayment_Initiated_SetsDeclinedStatusWithoutNewEvent()
    {
        var payment = NewPayment();

        payment.DeclinePayment();

        Assert.Equal(PaymentStatus.Declined, payment.Status);
        Assert.Null(payment.PaymentDate);
        Assert.IsType<PaymentInitiatedEvent>(Assert.Single(payment.Events));
    }

    [Theory]
    [InlineData(PaymentStatus.Declined)]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Refunded)]
    public void DeclinePayment_StatusOtherThanInitiated_ThrowsInvalidPaymentStatusException(PaymentStatus status)
        => Assert.Throws<InvalidPaymentStatusException>(() => InStatus(status).DeclinePayment());

    [Fact]
    public void RefundPayment_Completed_SetsRefundedStatusAndKeepsPaymentDate()
    {
        var payment = InStatus(PaymentStatus.Completed);

        payment.RefundPayment();

        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Equal(Later, payment.PaymentDate);
    }

    [Fact]
    public void RefundPayment_Completed_AddsNoNewEvent()
    {
        var payment = InStatus(PaymentStatus.Completed);

        payment.RefundPayment();

        Assert.Equal(2, payment.Events.Count);
    }

    [Theory]
    [InlineData(PaymentStatus.Initiated)]
    [InlineData(PaymentStatus.Declined)]
    [InlineData(PaymentStatus.Refunded)]
    public void RefundPayment_StatusOtherThanCompleted_ThrowsInvalidPaymentStatusException(PaymentStatus status)
        => Assert.Throws<InvalidPaymentStatusException>(() => InStatus(status).RefundPayment());
}
