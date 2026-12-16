namespace PutridParrot.Contracts.Tests;

public class GeneratedMemberTests
{
    [Test]
    public void Constructor_ChecksArgumentsBeforeAnythingRuns()
    {
        var log = new List<string>();
        var exception = Assert.Throws<ArgumentException>(() => _ = new Product(" ", 1, log))!;
        Assert.Multiple(() =>
        {
            Assert.That(exception.ParamName, Is.EqualTo("name"));
            Assert.That(log, Is.Empty);
        });

        var product = new Product("Tea", 2, log);
        Assert.Multiple(() =>
        {
            Assert.That(product.Name, Is.EqualTo("Tea"));
            Assert.That(log, Is.EqualTo(new[] { "base", "core" }));
        });
    }

    [Test]
    public void Constructor_ChecksInvariants() =>
        Assert.That(
            Assert.Throws<ContractException>(() => _ = new Product("Tea", 5000, []))!.Kind, Is.EqualTo(ContractKind.Invariant));

    [Test]
    public void Property_KeepsOldValueWhenRejected()
    {
        var product = new Product("Tea", 2, []);
        product.Name = "Milk";
        var exception = Assert.Throws<ArgumentException>(() => product.Name = "")!;
        Assert.Multiple(() =>
        {
            Assert.That(exception.ParamName, Is.EqualTo("Name"));
            Assert.That(product.Name, Is.EqualTo("Milk"));
        });
    }

    [Test]
    public void Property_ChecksInvariantsAfterSetButNotInit()
    {
        var range = new Span { Low = 5, High = 6 };
        Assert.Multiple(() =>
        {
            Assert.That(Assert.Throws<ContractException>(() => range.High = 1)!.Kind, Is.EqualTo(ContractKind.Invariant));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Span { Low = -1 });
        });
    }

    [Test]
    public void CustomConditions()
    {
        var product = new Product("Tea", 2, []);
        Assert.Multiple(() =>
        {
            Assert.That(product.Tag("ab"), Is.EqualTo("ab"));
            Assert.That(product.Tag(null), Is.Null);

            var argument = Assert.Throws<ArgumentException>(() => product.Tag("AB"))!;
            Assert.That(argument.ParamName, Is.EqualTo("tag"));
            Assert.That(argument.Message, Does.StartWith("must be lower case"));

            var result = Assert.Throws<ContractException>(() => product.Tag("toolong"))!;
            Assert.That(result.Message, Is.EqualTo("Postcondition failed: the return value must satisfy IsShort"));
        });
    }

    [Test]
    public void AdditionalConditions()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Limits.Check(1, 1, 10, "abc"), Is.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Limits.Check(0, 1, 10, "abc"));
            Assert.Throws<ArgumentOutOfRangeException>(() => Limits.Check(1, double.NaN, 10, "abc"));
            Assert.Throws<ArgumentOutOfRangeException>(() => Limits.Check(1, 1, 11, "abc"));
            Assert.Throws<ArgumentException>(() => Limits.Check(1, 1, 10, "abcd"));
            Assert.Throws<ArgumentNullException>(() => Limits.Check(1, 1, 10, null));
            Assert.Throws<ContractException>(() => Limits.Check(-1, 1, 10, "abc"));
        });
    }

    [Test]
    public void Inheritance_ChecksEveryLevel()
    {
        Assert.Multiple(() =>
        {
            Assert.DoesNotThrow(() => new Bottom().Set(1, 1, 1));
            Assert.That(Failure(() => new Bottom().Set(-1, 1, 1)), Is.EqualTo("IsTopValid"));
            Assert.That(Failure(() => new Bottom().Set(1, -1, 1)), Is.EqualTo("IsMiddleValid"));
            Assert.That(Failure(() => new Bottom().Set(1, 1, -1)), Is.EqualTo("IsBottomValid"));
            // No invariants of its own
            Assert.That(Failure(() => new Plain().Break()), Is.EqualTo("IsTopValid"));
        });

        static string? Failure(TestDelegate action) => Assert.Throws<ContractException>(action)!.Condition;
    }

    [Test]
    public async Task Async_ChecksResultAndInvariantsOnCompletion()
    {
        var worker = new Worker();
        Assert.That(await worker.AddAsync(1), Is.EqualTo(1));
        Assert.That(await worker.AddValueAsync(1), Is.EqualTo(2));

        // Throws directly, without a task
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = worker.AddAsync(200));

        var result = worker.AddAsync(-10);
        Assert.That(
            Assert.ThrowsAsync<ContractException>(async () => await result)!.Kind, Is.EqualTo(ContractKind.Postcondition));

        var invariant = worker.ResetAsync(-1);
        Assert.That(
            Assert.ThrowsAsync<ContractException>(async () => await invariant)!.Kind, Is.EqualTo(ContractKind.Invariant));

        var valueResult = worker.AddValueAsync(-10);
        Assert.That(
            Assert.ThrowsAsync<ContractException>(async () => await valueResult)!.Kind, Is.EqualTo(ContractKind.Postcondition));
        await worker.ResetValueAsync(0);
    }

    [Test]
    public void Async_KeepsCancellationAndExceptions()
    {
        var cancelled = new Worker().WaitAsync(new CancellationToken(canceled: true));
        Assert.CatchAsync<OperationCanceledException>(async () => await cancelled);
        Assert.That(cancelled.IsCanceled, Is.True);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await new Worker().FailAsync());
    }
}

public abstract class Logged
{
    protected Logged(List<string> log) => log.Add("base");
}

public partial class Product : Logged
{
    private readonly int _price;

    [GenerateContract]
    public partial Product([NotNullOrWhiteSpace] string name, [Positive] int price, List<string> log);

    private Product(string name, int price, List<string> log, ContractCore _) : base(log)
    {
        log.Add("core");
        _price = price;
        Name = name;
    }

    [GenerateContract, NotNullOrWhiteSpace]
    public partial string Name { get; set; }

    // Name is set while _price is already valid, so this holds throughout the constructor
    [Invariant]
    private bool IsPriceValid => _price <= 1000;

    [GenerateContract]
    [return: Satisfies(typeof(Rules), nameof(Rules.IsShort))]
    public partial string? Tag([Satisfies(nameof(IsLower), Message = "must be lower case")] string? tag);

    private string? TagCore(string? tag) => tag;

    private static bool IsLower(string text) => text.All(char.IsLower);
}

internal static class Rules
{
    public static bool IsShort(string text) => text.Length <= 3;
}

public partial class Span
{
    [GenerateContract, NonNegative]
    public partial int Low { get; init; }

    [GenerateContract]
    public partial int High { get; set; }

    [Invariant]
    private bool IsOrdered => Low <= High || High == 0;
}

public static partial class Limits
{
    [GenerateContract]
    [return: AtLeast(0)]
    public static partial int Check([NotZero] int a, [AtLeast(0.5)] double b, [AtMost(10)] int? c, [MaxLength(3)] string? d);

    private static int CheckCore(int a, double b, int? c, string? d) => a;
}

public partial class Top
{
    protected int A;

    [Invariant]
    private bool IsTopValid => A >= 0;
}

public partial class Middle : Top
{
    protected int B;

    [Invariant]
    private bool IsMiddleValid => B >= 0;
}

public sealed partial class Bottom : Middle
{
    private int _c;

    [Invariant]
    private bool IsBottomValid => _c >= 0;

    [GenerateContract]
    public partial void Set(int a, int b, int c);

    private void SetCore(int a, int b, int c) => (A, B, _c) = (a, b, c);
}

public partial class Plain : Top
{
    [GenerateContract]
    public partial void Break();

    private void BreakCore() => A = -1;
}

public partial class Worker
{
    private int _total;

    [Invariant]
    private bool IsTotalValid => _total >= -100 && _total != -1;

    [GenerateContract]
    [return: NonNegative]
    public partial Task<int> AddAsync([AtMost(100)] int value);

    private async Task<int> AddAsyncCore(int value)
    {
        await Task.Yield();
        return _total += value;
    }

    [GenerateContract]
    [return: NonNegative]
    public partial ValueTask<int> AddValueAsync(int value);

    private async ValueTask<int> AddValueAsyncCore(int value)
    {
        await Task.Yield();
        return _total += value;
    }

    [GenerateContract]
    public partial Task ResetAsync(int value);

    private async Task ResetAsyncCore(int value)
    {
        await Task.Yield();
        _total = value;
    }

    [GenerateContract]
    public partial ValueTask ResetValueAsync(int value);

    private ValueTask ResetValueAsyncCore(int value)
    {
        _total = value;
        return default;
    }

    [GenerateContract]
    public partial Task WaitAsync(CancellationToken cancellation);

    private Task WaitAsyncCore(CancellationToken cancellation) => Task.Delay(1000, cancellation);

    [GenerateContract]
    public partial Task FailAsync();

    private Task FailAsyncCore() => Task.FromException(new InvalidOperationException());
}
