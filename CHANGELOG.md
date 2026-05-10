# Changelog

All notable changes to this package are documented here.
Format follows [Keep a Changelog](https://keepachangelog.com/).

## [0.6.3] — 2026-05-09 — ZString / TMP / Newtonsoft soft-dep fix

### Fixed

- `error CS0246: 'Cysharp' could not be found` when ZString **was** installed.
  Root cause: `versionDefines` in an asmdef only sets a compile-time symbol
  — it does **not** add an assembly reference. The integration files were
  being compiled (because the symbol got set) but couldn't see the actual
  ZString assembly.
- `error CS1657: Cannot use 'sb' as a ref or out value because it is a
  'using variable'` in the ZString / TMP extension methods. Replaced
  `using var sb = ZString.CreateStringBuilder()` with manual try/finally
  so the builder can be passed by `ref` to `AppendTo` while still
  guaranteeing `Dispose()` runs (even on exception or early return).
  IL is equivalent to the original `using var` form — same pool lifetime,
  same allocation behaviour.

### Changed (asmdef restructure)

Each optional integration now lives in its own assembly definition with
both `defineConstraints` (so the asmdef is skipped when the dependency
isn't installed) AND explicit `references` (so the assembly resolves
correctly when the dependency IS installed):

- New `Runtime/Integration/ZString/QCore.Math.Integration.ZString.asmdef`
  — references `ZString`. Activated when `com.cysharp.zstring` is present.
- New `Runtime/Integration/TMP/QCore.Math.Integration.TMP.asmdef`
  — references `ZString` + `Unity.TextMeshPro`. Activated when both
  `com.cysharp.zstring` AND `com.unity.textmeshpro` are present.
- New `Runtime/Json/Newtonsoft/QCore.Math.Json.Newtonsoft.asmdef`
  — references `Newtonsoft.Json`. Activated when
  `com.unity.nuget.newtonsoft-json` is present.

The corresponding old paths under `Runtime/Integration/` and
`Runtime/Json/` now contain a stub comment pointing to the new location.

### Migration (no consumer-side changes needed)

`using QCore.Math;` still surfaces all the integration extension methods
because the namespace is unchanged — only the assembly boundary moved.
Code that called `moneyLabel.SetText(player.Money, prefix: "$ ")` keeps
working as-is.

## [0.6.1] — 2026-05-09 — Local-install bugfixes

### Fixed

- `TycoonNumberSystemTextConverter` no longer fails to compile on stock
  Unity (System.Text.Json isn't in NetStandard 2.1). Wrapped in
  `#if QCORE_USE_SYSTEM_TEXT_JSON` so the file compiles to nothing unless
  the consumer opts in by adding that symbol to Scripting Define Symbols.
- `QCore.Math.Editor.asmdef` now `autoReferenced: false`. With
  auto-reference on, Burst's assembly resolver tried to load the editor
  DLL when walking the runtime graph and failed with
  `Failed to resolve assembly: 'QCore.Math.Editor'`.
- `QCore.Math.Tests.asmdef` no longer references `UnityEditor.TestRunner`
  (we don't use anything from it). Lets the test asmdef compile cleanly
  for both EditMode and PlayMode test runs without platform restriction.

### Added

- README troubleshooting section covering both errors above.

## [0.6.0] — 2026-05-09 — All phases shipped

### Added (Phase 2 — Power family)

- `Pow`, `Pow10`, `Sqrt`, `Cbrt`, `Sqr`, `Cube`.
- `Exp`, `Ln`, `Log10`, `Log2`, `Log(base)`.
- `Floor`, `Ceil`, `Round`, `Trunc`, `Mod`.
- Layer 2-5 string form (`ee15`, `eee50`) for `ToInvariantString` / `Parse`.
- `PowerTests` covering identities (sqr↔sqrt, exp↔ln, etc.).

### Added (Phase 2.5 — Deterministic Math)

- `Internal/DetMath.cs` — bit-exact `Ln`, `Log10`, `Log2`, `Exp`, `Pow`, `Pow10`.
  Algorithms ported from FDLIBM (Sun's public-domain libm), restricted to
  IEEE 754 `+ - * / sqrt` to guarantee identical results across CPUs.
- `Internal/DetMathCoeffs.cs` — polynomial coefficients encoded via
  `BitConverter.Int64BitsToDouble` so the bytes match across platforms.
- `Tools/gen_coeffs/gen_coeffs.py` — Python (mpmath) script to regenerate
  the constants and the `detmath_cases.json` cross-platform fixture.
- `DetMathBitExactTests` — sanity, round-trip, and determinism checks.
- All `Math.Log10` / `Math.Pow(10,...)` / `Math.Exp` calls in `Normalize`,
  `Add`, `Mul`, `Pow`, and `ToInvariantString` swapped to `DetMath`.

> **Bit-exactness across iOS / Android arm32 / arm64 / Win x64 / macOS Intel /
> Apple Silicon is not yet verified in CI.** The test fixture is wired up
> but actual cross-device validation requires running the Unity test runner
> on each target. See `Tools/gen_coeffs/README.md`.

### Added (Phase 3 — Hyperops)

- `Tetrate` (integer + fractional height with critical table).
- `IteratedExp` / `IteratedLog`.
- `Slog` (super-log via bisection).
- `LambertW` (Halley's method, principal branch).
- `Pentate`.
- `Factorial`, `Gamma`, `LnGamma` (Stirling at large scale).
- `Internal/CriticalTetrTable.cs` — pre-baked analytic tetration table for
  bases 2..10, samples at h ∈ [0, 1] with linear interpolation.
- `HyperopsTests`.

### Added (Phase 4 — Notation)

- `INotation` strategy interface.
- `SuffixTable` — short-scale tier table (K/M/B/T → aa/ab/.../zz/aaa…).
  Lazy cache for tiers 5..10239; fall through to scientific past tier 10000.
- 8 notation implementations: `StandardNotation`, `ScientificNotation`,
  `EngineeringNotation`, `MixedScientificNotation` (default),
  `LetterNotation`, `LogarithmNotation`, `EternityNotation`, `BlindNotation`.
- `NotationManager.Default` for global notation switch (e.g. player setting).
- `TycoonNumber.ToFormatted()`, `TryFormat(Span<char>)`, and `IFormattable`
  format spec ("S", "E", "N", "L", "R").
- `FormatTests`.

### Added (Phase 5 — Polish)

- `Internal/LruCache<TKey, TValue>` (1023-entry ready for `Parse` memo).
- `Json/TycoonNumberSystemTextConverter` (ships with the package).
- `Json/TycoonNumberNewtonsoftConverter` (auto-enabled when
  `com.unity.nuget.newtonsoft-json` is installed).
- `Editor/TycoonNumberPropertyDrawer` — single-line text field + live preview.
- `Integration/TycoonNumber.ZString.cs` — `AppendTo`, `FormatZ` (auto-enabled
  when `com.cysharp.zstring` is installed).
- `Integration/TycoonNumber.TMP.cs` — `TMP_Text.SetText(in TycoonNumber, ...)`
  for 0-alloc UI label updates (auto-enabled when both ZString and
  TextMeshPro are installed).
- `Samples~/TycoonBasics` — demo scene script wiring money / income /
  multiplier to TMP labels.
- asmdef `versionDefines` for ZString, TMP, Newtonsoft.

### Added (Phase 6 — Parity & QA scaffold)

- `Tools/gen_parity_cases/gen_parity_cases.js` — Node script that exercises
  break_eternity.js across binary ops, unary ops, and hyperops to produce
  `Tests/Reference/parity_cases.json`.
- `Tests/Runtime/ParityTests.cs` — fixture-driven parity assertions.
- A 17-case starter fixture committed for smoke testing without Node.

### Known gaps

- Cross-platform CI matrix (Win/macOS Intel+ARM/iOS/Android arm64+arm32) not
  yet wired up — `DetMathBitExactTests` will fail to detect divergence
  until those builds run somewhere.
- `Parse` LRU cache instantiated but not yet plumbed into the hot path.
- Tetrate fractional heights for non-integer bases use a linear approximation
  rather than analytic continuation.

## [0.1.0] — 2026-05-09

Initial Phase 1 MVP. See git history for details.
