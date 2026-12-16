# PutridParrot.Contracts

Design by contract for .NET 10 and later. Put conditions on your methods, properties and constructors as attributes, and a source generator writes the checks. The package also has contracts and argument guards to call directly, and no runtime dependencies.

```
dotnet add package PutridParrot.Contracts
```

```csharp
using PutridParrot.Contracts;

public partial class Account
{
    private decimal _balance;

    [Invariant("the balance must not be negative")]
    private bool IsBalanceValid => _balance >= 0;

    [GenerateContract]
    [return: NonNegative]
    public partial Task<decimal> WithdrawAsync([Positive] decimal amount);

    private async Task<decimal> WithdrawAsyncCore(decimal amount)
    {
        await SaveAsync(_balance - amount);
        return _balance -= amount;
    }
}
```

`WithdrawAsync(-5)` throws an `ArgumentOutOfRangeException` before your code runs. A withdrawal that breaks the return condition or the invariant throws a `ContractException` when the task completes.

## Why not just use .NET?

| .NET has | Use it when | This package adds |
|---|---|---|
| `ArgumentNullException.ThrowIfNull` and similar | You only need simple argument checks | Conditions on results and object state, and guards that return the value |
| `Debug.Assert` | A check should only run in Debug builds | Checks that run in every build |
| `System.Diagnostics.Contracts` | You maintain code that already uses it | Checks that work: that class needs a rewriting tool that is no longer maintained |
| DataAnnotations | A framework validates your input models | Checks that run on every call, without a validator |

## Generated contracts

Mark a partial member with `[GenerateContract]`, in a partial type.

### Methods

Write the body in a method with the same signature and the suffix `Core`, as above. The generated method checks the parameters, calls `Core`, then checks the return value and the invariants.

If the method returns `Task` or `ValueTask`, bad arguments still throw immediately. The result and invariants are checked when the task completes, and a failure is reported through the task.

### Properties

```csharp
[GenerateContract, NotNullOrWhiteSpace]
public partial string Name { get; set; } = "Unnamed";
```

The generated property stores the value. Each new value is checked first, so a rejected one leaves the old value in place. Invariants are checked after `set`, but not after `init`, because an object initializer may not have finished.

### Constructors

Write the body in a private constructor with the same parameters, followed by a `ContractCore`:

```csharp
[GenerateContract]
public partial Account([NotNullOrWhiteSpace] string owner, decimal balance);

private Account(string owner, decimal balance, ContractCore _)
{
    Owner = owner;
    _balance = balance;
}
```

Arguments are checked before field initializers, the base constructor and the body. Invariants are checked at the end.

### Conditions

| Attribute | Use on |
|---|---|
| `NonNull` | Reference types and nullable value types |
| `NotNullOrEmpty`, `NotNullOrWhiteSpace`, `MaxLength` | Strings |
| `NotEmpty` | Sequences and `Guid` |
| `Positive`, `NonNegative`, `NotZero`, `Finite` | Any numeric type |
| `AtLeast`, `AtMost`, `InRange` | Built-in numeric types |
| `Defined` | Enums |
| `Satisfies` | Any type, using your own method |

`Satisfies` calls a static method that takes the value and returns `bool`:

```csharp
[GenerateContract]
public partial void Add([Satisfies(nameof(IsSku), Message = "must be a valid SKU")] string sku);

private void AddCore(string sku) => _skus.Add(sku);

private static bool IsSku(string sku) => sku.Length == 8;
```

To use a method of another type, write `[Satisfies(typeof(Rules), nameof(Rules.IsSku))]`.

On a nullable value type, every condition except `NonNull` accepts null. `Satisfies` also accepts null for a nullable reference type, unless your method's parameter is nullable too; then your method decides.

### Invariants

Mark a `bool` property or parameterless method with `[Invariant]`. The generator adds a `CheckInvariants()` method, which generated members call and you can call yourself. It checks base classes first, then the type itself.

### Limits

- Failed checks don't undo changes. If a method breaks an invariant, the exception is thrown but the object stays changed.
- Members that aren't generated don't check invariants unless they call `CheckInvariants()`.
- A member generated in a base class checks only the invariants of that class and its own base classes, even on a derived object.
- Setting a generated property inside a constructor checks the invariants at that point. Set the fields that they depend on first.
- After an asynchronous method, invariants may be checked on a different thread, and can see changes made by other calls still in progress.
- Invariants of a struct are not checked after its asynchronous methods.
- The items of an `IAsyncEnumerable` are not checked.
- Property accessors can't have their own code, and indexers can't be generated.

### Diagnostics

| ID | Problem |
|---|---|
| `PPC001` | The member or a containing type is not partial, or the member already has a body |
| `PPC002` | The matching `Core` method, or constructor with a `ContractCore`, is missing |
| `PPC003` | The attribute can't be used on that type or member |
| `PPC004` | The bounds of a condition are out of order or don't fit the type |
| `PPC005` | Invariants are not checked after an asynchronous method of a struct (warning) |
| `PPC006` | The method named by `Satisfies` is missing or unsuitable |

## Contracts

Use these for conditions that don't fit an attribute:

```csharp
static List<int> Slice(List<int> items, int start, int count)
{
    Contract.Requires(start + count <= items.Count, $"start = {start}, count = {count}");

    return Contract.Ensures(items.GetRange(start, count), r => r.Count == count);
}
```

Failures include the source text of the condition:

```
Precondition failed: start + count <= items.Count (start = 3, count = 2)
```

| Method | Meaning | Throws |
|---|---|---|
| `Requires` | The caller must make this true | `ArgumentException` |
| `Ensures` | The method promises this when it returns | `ContractException` |
| `Invariant` | This is always true of the object | `ContractException` |
| `Unreachable` | This code never runs | `ContractException` |

Checks run in both Debug and Release builds. An interpolated message is only built if the check fails.

## Guards

A guard checks an argument and returns it. If the check fails, it throws a standard `ArgumentException`, `ArgumentNullException` or `ArgumentOutOfRangeException` that names the argument.

```csharp
public Order(string? customer, int quantity)
{
    _customer = Guard.NotNullOrWhiteSpace(customer);
    _quantity = Guard.InRange(quantity, 1, 100);
}
```

| Guards | Accept |
|---|---|
| `NotNull` | Reference types and nullable value types |
| `NotNullOrEmpty`, `NotNullOrWhiteSpace`, `MaxLength` | Strings |
| `NotEmpty` | Sequences and `Guid` |
| `Positive`, `NonNegative`, `NotZero`, `Finite` | Any numeric type |
| `AtLeast`, `AtMost`, `InRange`, `Ordered` | Comparable structs, such as numbers and dates |
| `Defined` | Enums |

Numeric and range checks, in guards and attributes, always reject `NaN`.

## Requirements

.NET 10 or later, and a compiler with C# 14: the .NET 10 SDK or Visual Studio 2026.

## Name clashes

Two names also exist in .NET. If a file imports both namespaces, add the alias you need:

```csharp
using Contract = PutridParrot.Contracts.Contract;                    // System.Diagnostics.Contracts
using MaxLengthAttribute = PutridParrot.Contracts.MaxLengthAttribute; // System.ComponentModel.DataAnnotations
```

## License

[MIT](https://github.com/putridparrot/PutridParrot.Contracts/blob/main/LICENSE)
