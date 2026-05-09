# DetMath coefficient generator

Regenerate `Runtime/Internal/DetMathCoeffs.cs` and `Tests/Reference/detmath_cases.json` offline.

## Setup

```bash
cd Tools/gen_coeffs
python3 -m venv .venv
source .venv/bin/activate
pip install mpmath
```

## Regenerate coefficients

```bash
python3 gen_coeffs.py > ../../Runtime/Internal/DetMathCoeffs.cs
```

Then run `DetMathBitExactTests` on every supported platform to verify the new constants hold across architectures.

## Regenerate parity fixture

```bash
python3 gen_coeffs.py --emit-fixture > ../../Tests/Reference/detmath_cases.json
```

The fixture is consumed by `DetMathBitExactTests.cs` to verify each platform produces the same bits as the reference (mpmath @ 60 decimal digits of precision).

## When to regenerate

- Tightening polynomial degree (longer / shorter coefficient list).
- Switching reference algorithm (e.g. Padé → minimax via Sollya).
- Adding a new operation to `DetMath`.

If you only fix a typo or comment in `DetMathCoeffs.cs`, do NOT regenerate — the script's output is canonical, hand-edits will be wiped on the next regen.
