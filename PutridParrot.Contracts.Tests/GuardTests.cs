using System.Collections;

namespace PutridParrot.Contracts.Tests;

public class GuardTests
{
    private static void Fails<T>(TestDelegate action, string name, string message) where T : ArgumentException
    {
        var exception = Assert.Throws<T>(action)!;
        Assert.Multiple(() =>
        {
            Assert.That(exception.ParamName, Is.EqualTo(name));
            Assert.That(exception.Message, Does.StartWith(message));
        });
    }

    [Test]
    public void NotNull_ReturnsReferenceOrUnwrappedValue()
    {
        string? text = "a";
        int? number = 5;
        int unwrapped = Guard.NotNull(number);
        Assert.Multiple(() =>
        {
            Assert.That(Guard.NotNull(text), Is.SameAs(text));
            Assert.That(unwrapped, Is.EqualTo(5));
        });
    }

    [Test]
    public void NotNull_RejectsNull()
    {
        string? text = null;
        int? number = null;
        Fails<ArgumentNullException>(() => Guard.NotNull(text), "text", "");
        Fails<ArgumentNullException>(() => Guard.NotNull(number), "number", "");
    }

    [Test]
    public void Strings()
    {
        string? missing = null;
        var empty = "";
        var blank = " \t";
        Assert.Multiple(() =>
        {
            Assert.That(Guard.NotNullOrEmpty(blank), Is.EqualTo(blank));
            Assert.That(Guard.NotNullOrWhiteSpace("a"), Is.EqualTo("a"));
            Assert.That(Guard.MaxLength("abc", 3), Is.EqualTo("abc"));
        });
        Fails<ArgumentNullException>(() => Guard.NotNullOrEmpty(missing), "missing", "");
        Fails<ArgumentException>(() => Guard.NotNullOrEmpty(empty), "empty", "Value must not be empty.");
        Fails<ArgumentNullException>(() => Guard.NotNullOrWhiteSpace(missing), "missing", "");
        Fails<ArgumentException>(() => Guard.NotNullOrWhiteSpace(blank), "blank", "Value must not be empty or white space.");
        Fails<ArgumentNullException>(() => Guard.MaxLength(missing, 3), "missing", "");
        Fails<ArgumentException>(() => Guard.MaxLength(blank, 1), "blank", "Value must have a length of at most 1, but has 2.");
    }

    [Test]
    public void NotEmpty_Sequences()
    {
        var list = new List<int> { 1 };
        List<int> returned = Guard.NotEmpty(list);
        Assert.That(returned, Is.SameAs(list));

        List<int>? missing = null;
        int[] none = [];
        var lazy = Enumerable.Range(0, 3).Where(n => n > 5);
        Fails<ArgumentNullException>(() => Guard.NotEmpty(missing), "missing", "");
        Fails<ArgumentException>(() => Guard.NotEmpty(none), "none", "Value must not be empty.");
        Fails<ArgumentException>(() => Guard.NotEmpty(lazy), "lazy", "Value must not be empty.");
        Fails<ArgumentException>(() => Guard.NotEmpty(""), "\"\"", "Value must not be empty.");
    }

    [Test]
    public void NotEmpty_DisposesEnumerator()
    {
        var sequence = new DisposeTracker();
        Guard.NotEmpty(sequence);
        Assert.That(sequence.IsDisposed, Is.True);
    }

    [Test]
    public void NotEmpty_Guid()
    {
        var id = Guid.NewGuid();
        var none = Guid.Empty;
        Assert.That(Guard.NotEmpty(id), Is.EqualTo(id));
        Fails<ArgumentException>(() => Guard.NotEmpty(none), "none", "Value must not be empty.");
    }

    [Test]
    public void Numbers_AcceptAnyNumericType()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Guard.Positive(1), Is.EqualTo(1));
            Assert.That(Guard.Positive(0.1m), Is.EqualTo(0.1m));
            Assert.That(Guard.NonNegative(0L), Is.EqualTo(0L));
            Assert.That(Guard.NonNegative(0f), Is.EqualTo(0f));
            Assert.That(Guard.NotZero(-1), Is.EqualTo(-1));
            Assert.That(Guard.Finite(1.5), Is.EqualTo(1.5));
        });
    }

    [Test]
    public void Numbers_RejectInvalidValues()
    {
        var zero = 0;
        var negative = -0.5;
        var infinite = double.PositiveInfinity;
        Fails<ArgumentOutOfRangeException>(() => Guard.Positive(zero), "zero", "Value must be positive.");
        Fails<ArgumentOutOfRangeException>(() => Guard.NonNegative(negative), "negative", "Value must not be negative.");
        Fails<ArgumentOutOfRangeException>(() => Guard.NotZero(zero), "zero", "Value must be a number other than zero.");
        Fails<ArgumentOutOfRangeException>(() => Guard.Finite(infinite), "infinite", "Value must be a finite number.");
        Assert.That(
            Assert.Throws<ArgumentOutOfRangeException>(() => Guard.NonNegative(negative))!.ActualValue, Is.EqualTo(-0.5));
    }

    [Test]
    public void EveryNumericGuard_RejectsNaN()
    {
        const double nan = double.NaN;
        TestDelegate[] guards =
        [
            () => Guard.Positive(nan), () => Guard.NonNegative(nan), () => Guard.NotZero(nan), () => Guard.Finite(nan),
            () => Guard.AtLeast(nan, 0), () => Guard.AtMost(nan, 0), () => Guard.InRange(nan, 0, 1)
        ];
        Assert.Multiple(() =>
        {
            foreach (var guard in guards)
                Assert.Throws<ArgumentOutOfRangeException>(guard);
            Assert.Throws<ArgumentException>(() => Guard.Ordered(nan, 1));
            Assert.Throws<ArgumentException>(() => Guard.Ordered(0, nan));
        });
    }

    [Test]
    public void Ranges_IncludeTheirBounds()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Guard.AtLeast(3, 3), Is.EqualTo(3));
            Assert.That(Guard.AtMost(3, 3), Is.EqualTo(3));
            Assert.That(Guard.InRange(1, 1, 3), Is.EqualTo(1));
            Assert.That(Guard.InRange(3, 1, 3), Is.EqualTo(3));
            Assert.That(Guard.Ordered(2, 2), Is.EqualTo((2, 2)));
        });

        var n = 4;
        Fails<ArgumentOutOfRangeException>(() => Guard.AtLeast(n, 5), "n", "Value must be at least 5.");
        Fails<ArgumentOutOfRangeException>(() => Guard.AtMost(n, 3), "n", "Value must be at most 3.");
        Fails<ArgumentOutOfRangeException>(() => Guard.InRange(n, 1, 3), "n", "Value must be between 1 and 3.");
    }

    [Test]
    public void Ranges_WorkWithDates()
    {
        var start = new DateTime(2026, 1, 2);
        var end = new DateTime(2026, 1, 1);
        Assert.That(Guard.AtLeast(start, end), Is.EqualTo(start));
        Assert.Throws<ArgumentException>(() => Guard.Ordered(start, end));
    }

    [Test]
    public void Ordered_NamesBothArguments()
    {
        var low = 2.5;
        var high = 1;
        Fails<ArgumentException>(
            () => Guard.Ordered(low, high), "low", "low must not be greater than high, but low = 2.5 and high = 1.");
    }

    [Test]
    public void Defined()
    {
        var unknown = (DayOfWeek)9;
        Assert.That(Guard.Defined(DayOfWeek.Friday), Is.EqualTo(DayOfWeek.Friday));
        Fails<ArgumentOutOfRangeException>(() => Guard.Defined(unknown), "unknown", "Value is not defined by DayOfWeek.");
    }

    private sealed class DisposeTracker : IEnumerable<int>
    {
        public bool IsDisposed { get; private set; }

        public IEnumerator<int> GetEnumerator()
        {
            try
            {
                yield return 1;
            }
            finally
            {
                IsDisposed = true;
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
