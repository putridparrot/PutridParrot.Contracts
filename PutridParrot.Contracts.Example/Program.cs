using PutridParrot.Contracts;

var account = new Account("Ada", 100);
await TryAsync("withdraw 30", () => account.WithdrawAsync(30));
await TryAsync("withdraw -5", () => account.WithdrawAsync(-5));
await TryAsync("withdraw 500", () => account.WithdrawAsync(500));
Try("blank owner", () => new Account(" ", 0));
Try("negative balance", () => new Account("Bob", -1));
Try("rename", () => account.Owner = "Grace");
Try("rename to blank", () => account.Owner = "");
Try("reference", () => account.Describe("AB-1"));
Try("bad reference", () => account.Describe("1"));
Try("slice", () => string.Join(", ", Slice([1, 2, 3, 4], 1, 2)));
Try("slice too far", () => Slice([1, 2, 3, 4], 3, 2));

static void Try(string label, Func<object> action) =>
    TryAsync(label, () => Task.FromResult(action())).GetAwaiter().GetResult();

static async Task TryAsync<T>(string label, Func<Task<T>> action)
{
    try
    {
        Console.WriteLine($"{label}: {await action()}");
    }
    catch (Exception e) when (e is ArgumentException or ContractException)
    {
        Console.WriteLine($"{label}: {e.GetType().Name}: {e.Message.ReplaceLineEndings(" ")}");
    }
}

// Guards and contracts called directly
static List<int> Slice(List<int> items, int start, int count)
{
    Guard.NonNegative(start);
    Guard.NonNegative(count);
    Contract.Requires(start + count <= items.Count, $"start = {start}, count = {count}, items = {items.Count}");

    return Contract.Ensures(items.GetRange(start, count), r => r.Count == count);
}

// Contracts generated from attributes
public partial class Account
{
    private decimal _balance;

    [GenerateContract]
    public partial Account([NotNullOrWhiteSpace] string owner, decimal balance);

    private Account(string owner, decimal balance, ContractCore _)
    {
        _balance = balance;
        Owner = owner;
    }

    [GenerateContract, NotNullOrWhiteSpace]
    public partial string Owner { get; set; }

    [Invariant("the balance must not be negative")]
    private bool IsBalanceValid => _balance >= 0;

    [GenerateContract]
    public partial Task<decimal> WithdrawAsync([Positive] decimal amount);

    private async Task<decimal> WithdrawAsyncCore(decimal amount)
    {
        Contract.Requires(amount <= _balance, $"amount = {amount}, balance = {_balance}");
        await Task.Delay(10); // save the change
        return _balance -= amount;
    }

    [GenerateContract]
    public partial string Describe([Satisfies(nameof(IsReference), Message = "must look like AB-1")] string reference);

    private string DescribeCore(string reference) => $"{reference}: {Owner}, {_balance}";

    private static bool IsReference(string text) => text.IndexOf('-') == 2;
}
