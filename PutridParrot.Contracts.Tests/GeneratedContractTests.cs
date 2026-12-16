namespace PutridParrot.Contracts.Tests;

public class GeneratedContractTests
{
    [Test]
    public void ValidCall_ReturnsTheCoreResult()
    {
        var account = new Account(100);
        Assert.That(account.Withdraw(30), Is.EqualTo(70));
    }

    [Test]
    public void InvalidArgument_ThrowsBeforeTheCoreRuns()
    {
        var account = new Account(100);
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => account.Withdraw(-1))!;
        Assert.Multiple(() =>
        {
            Assert.That(exception.ParamName, Is.EqualTo("amount"));
            Assert.That(account.Balance, Is.EqualTo(100));
        });
    }

    [Test]
    public void InvalidResult_ThrowsPostcondition()
    {
        var exception = Assert.Throws<ContractException>(() => new Account(10).Withdraw(20))!;
        Assert.Multiple(() =>
        {
            Assert.That(exception.Kind, Is.EqualTo(ContractKind.Postcondition));
            Assert.That(exception.Message, Is.EqualTo("Postcondition failed: the return value must not be negative"));
        });
    }

    [Test]
    public void BrokenInvariant_Throws()
    {
        var fromMethod = Assert.Throws<ContractException>(() => new Account(10).Adjust(-20))!;
        var fromConstructor = Assert.Throws<ContractException>(() => _ = new Account(-1))!;
        Assert.Multiple(() =>
        {
            Assert.That(fromMethod.Kind, Is.EqualTo(ContractKind.Invariant));
            Assert.That(fromMethod.Condition, Is.EqualTo("IsBalanceValid"));
            Assert.That(fromMethod.Message, Is.EqualTo("Invariant failed: IsBalanceValid (the balance must not be negative)"));
            Assert.That(fromConstructor.Kind, Is.EqualTo(ContractKind.Invariant));
        });
    }

    [Test]
    public async Task AsyncMethod_ChecksArgumentsImmediately()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = Shapes.DelayAsync(-1));
        Assert.That(await Shapes.DelayAsync(1), Is.EqualTo(1));
    }

    [Test]
    public void ByReferenceParameters()
    {
        var total = 1;
        Assert.That(Shapes.TryAdd(ref total, 2, out var previous, 3, 4), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(total, Is.EqualTo(10));
            Assert.That(previous, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => Shapes.TryAdd(ref total, 2, out _));
        });
    }

    [Test]
    public void GenericMethod()
    {
        Assert.That(Shapes.Largest<int, List<int>>([1, 3, 2]), Is.EqualTo(3));
        Assert.Throws<ArgumentException>(() => Shapes.Largest<int, List<int>>([]));
        Assert.Throws<ContractException>(() => Shapes.Largest<int, List<int>>([-1]));
    }

    [Test]
    public void Nullable_SkipsNullButChecksValues()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Shapes.Scale(null), Is.Null);
            Assert.That(Shapes.Scale(5), Is.EqualTo(0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.Scale(101));
            Assert.Throws<ContractException>(() => Shapes.Scale(50));
        });
    }

    [Test]
    public void KeywordNames()
    {
        Assert.That(
            Assert.Throws<ArgumentNullException>(() => Shapes.@switch(null))!.ParamName, Is.EqualTo("class"));
    }

    [Test]
    public void ReadOnlyStruct_AndNestedGenericTypes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(new Percentage(50).Of(10), Is.EqualTo(5));
            Assert.Throws<ContractException>(() => new Percentage(150).Of(10));
            Assert.That(new Outer<string>.Inner().Echo("a"), Is.EqualTo("a"));
            Assert.Throws<ArgumentNullException>(() => new Outer<string>.Inner().Echo(null));
        });
    }

    [Test]
    public void RefReturn_RefersToTheOriginal()
    {
        int[] values = [1, 2];
        Shapes.Item(values, 1) = 9;
        Assert.That(values[1], Is.EqualTo(9));
    }
}

public partial class Account
{
    public Account(decimal balance)
    {
        Balance = balance;
        CheckInvariants();
    }

    public decimal Balance { get; private set; }

    [Invariant("the balance must not be negative")]
    private bool IsBalanceValid => Balance >= 0;

    [GenerateContract]
    [return: NonNegative]
    public partial decimal Withdraw([Positive] decimal amount);

    private decimal WithdrawCore(decimal amount) => Balance -= amount;

    [GenerateContract]
    public partial void Adjust(decimal amount);

    private void AdjustCore(decimal amount) => Balance += amount;
}

public static partial class Shapes
{
    [GenerateContract]
    public static partial Task<int> DelayAsync([NonNegative] int milliseconds);

    private static async Task<int> DelayAsyncCore(int milliseconds)
    {
        await Task.Delay(milliseconds);
        return milliseconds;
    }

    [GenerateContract]
    internal static partial bool TryAdd(
        [Positive] ref int total, in int first, out int previous, [NotEmpty] params int[] rest);

    private static bool TryAddCore(ref int total, in int first, out int previous, int[] rest)
    {
        previous = total;
        total += first + rest.Sum();
        return true;
    }

    [GenerateContract]
    [return: Positive]
    public static partial T Largest<T, TList>([NotEmpty] TList items)
        where T : struct, System.Numerics.INumber<T>
        where TList : class, IReadOnlyList<T>;

    private static TItem LargestCore<TItem, TItems>(TItems items)
        where TItem : struct, System.Numerics.INumber<TItem>
        where TItems : class, IReadOnlyList<TItem> => items.Max();

    [GenerateContract]
    [return: InRange(0, 1.5)]
    public static partial double? Scale([InRange(0, 100)] byte? value);

    private static double? ScaleCore(byte? value) => value / 10.0;

    [GenerateContract]
    public static partial void @switch([NonNull] string? @class);

    private static void switchCore(string? @class)
    {
    }

    [GenerateContract]
    [return: NonNegative]
    public static partial ref int Item([NonNull] int[] values, [NonNegative] int index);

    private static ref int ItemCore(int[] values, int index) => ref values[index];
}

public readonly partial record struct Percentage(int Value)
{
    [Invariant]
    private bool IsValid() => Value is >= 0 and <= 100;

    [GenerateContract]
    public partial double Of(double amount);

    private double OfCore(double amount) => amount * Value / 100;
}

public partial class Outer<T> where T : class
{
    public partial class Inner
    {
        [GenerateContract]
        [return: NonNull]
        public partial T Echo([NonNull] T? value);

        private T EchoCore(T value) => value;
    }
}
