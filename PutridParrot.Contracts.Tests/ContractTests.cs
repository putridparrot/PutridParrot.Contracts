using System.Globalization;

namespace PutridParrot.Contracts.Tests;

public class ContractTests
{
    private int _messagesBuilt;

    private int CountMessage() => ++_messagesBuilt;

    [SetUp]
    public void SetUp() => _messagesBuilt = 0;

    [Test]
    public void Requires_ReportsTheCondition()
    {
        var count = -1;
        Assert.Multiple(() =>
        {
            Assert.That(Assert.Throws<ArgumentException>(() => Contract.Requires(count >= 0))!.Message,
                Is.EqualTo("Precondition failed: count >= 0"));
            Assert.That(Assert.Throws<ArgumentException>(() => Contract.Requires(count >= 0, "too few"))!.Message,
                Is.EqualTo("Precondition failed: count >= 0 (too few)"));
            Assert.That(Assert.Throws<ArgumentException>(() => Contract.Requires(count >= 0, $"count = {count}"))!.Message,
                Is.EqualTo("Precondition failed: count >= 0 (count = -1)"));
        });
    }

    [Test]
    public void EnsuresAndInvariant_ThrowContractException()
    {
        var total = -1;
        var ensures = Assert.Throws<ContractException>(() => Contract.Ensures(total >= 0))!;
        var invariant = Assert.Throws<ContractException>(() => Contract.Invariant(total >= 0, $"total = {total}"))!;
        Assert.Multiple(() =>
        {
            Assert.That(ensures.Kind, Is.EqualTo(ContractKind.Postcondition));
            Assert.That(ensures.Condition, Is.EqualTo("total >= 0"));
            Assert.That(ensures.Message, Is.EqualTo("Postcondition failed: total >= 0"));
            Assert.That(invariant.Kind, Is.EqualTo(ContractKind.Invariant));
            Assert.That(invariant.Message, Is.EqualTo("Invariant failed: total >= 0 (total = -1)"));
        });
    }

    [Test]
    public void Ensures_ReturnsTheResult()
    {
        Assert.That(Contract.Ensures(5, r => r > 0), Is.EqualTo(5));
        var exception = Assert.Throws<ContractException>(() => Contract.Ensures(-5, r => r > 0))!;
        Assert.That(exception.Message, Is.EqualTo("Postcondition failed: r => r > 0 (the result was -5)"));
    }

    [Test]
    public void PassingChecks_NeverBuildTheMessage()
    {
        var ok = true;
        Contract.Requires(ok, $"{CountMessage()}");
        Contract.Ensures(ok, $"{CountMessage()}");
        Contract.Invariant(ok, $"{CountMessage()}");
        Assert.That(_messagesBuilt, Is.Zero);

        Assert.Throws<ArgumentException>(() => Contract.Requires(!ok, $"{CountMessage()}"));
        Assert.That(_messagesBuilt, Is.EqualTo(1));
    }

    [Test]
    public void Messages_SupportFormatsAndIgnoreTheCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var ok = false;
            var text = "x";
            var exception = Assert.Throws<ArgumentException>(
                () => Contract.Requires(ok, $"{1.5}|{2.75:F1}|{7,3}|{7,-3:D2}|{text}"))!;
            Assert.That(exception.Message, Is.EqualTo("Precondition failed: ok (1.5|2.8|  7|07 |x)"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Test]
    public void Unreachable_AlwaysThrows()
    {
        var exception = Assert.Throws<ContractException>(() => Contract.Unreachable("bad state"))!;
        Assert.Multiple(() =>
        {
            Assert.That(exception.Kind, Is.EqualTo(ContractKind.Unreachable));
            Assert.That(exception.Message, Is.EqualTo("Unreachable code was reached: bad state"));
            Assert.Throws<ContractException>(() => Contract.Unreachable<int>());
        });
    }

    // These compile without warnings only if null analysis understands the checks
    [Test]
    public void NullAnalysis_UnderstandsChecks()
    {
        Assert.That(Length("abc") + GuardedLength("abc"), Is.EqualTo(6));

        static int Length(string? text)
        {
            Contract.Requires(text is not null, "text is missing");
            return text.Length;
        }

        static int GuardedLength(string? text)
        {
            Guard.NotNullOrEmpty(text);
            return text.Length;
        }
    }
}
