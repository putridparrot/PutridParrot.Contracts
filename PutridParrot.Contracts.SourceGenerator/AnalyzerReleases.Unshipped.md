; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
PPC001 | PutridParrot.Contracts | Error | Method or containing type is not partial
PPC002 | PutridParrot.Contracts | Error | The matching Core method or constructor is missing
PPC003 | PutridParrot.Contracts | Error | Contract attribute cannot be used here
PPC004 | PutridParrot.Contracts | Error | Contract bounds are not valid
PPC005 | PutridParrot.Contracts | Warning | Invariants are not checked after an async method of a struct
PPC006 | PutridParrot.Contracts | Error | Method for a custom condition is not valid
