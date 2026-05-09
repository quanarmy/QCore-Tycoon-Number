# Parity test fixture generator

Generates `Tests/Reference/parity_cases.json` by running break_eternity.js on
random inputs and recording the canonical `toString()` of each result.

## Setup

```bash
cd Tools/gen_parity_cases
npm install break_eternity.js
```

## Generate

```bash
node gen_parity_cases.js > ../../Tests/Reference/parity_cases.json
```

Recommended fixture size: ~5000 cases (covers all binary ops + unary +
hyperops with adequate randomness). Re-generate when:

- Any arithmetic algorithm changes in `Runtime/TycoonNumber.*.cs`.
- The break_eternity.js dependency is upgraded (verify behaviour didn't drift).

## Consuming the fixture

`Tests/Runtime/ParityTests.cs` loads this file and runs each case:

```csharp
[TestCaseSource(nameof(LoadCases))]
public void Parity(ParityCase c) { ... }
```

Tolerance:
- Layer / sign:  exact match (any drift is a real bug)
- Mag:           relative ≤ 1e-12 if not deterministic build, exact match otherwise
