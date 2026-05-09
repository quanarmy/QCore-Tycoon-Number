# Q-Core Tycoon Number

Big-number type for tycoon / idle games on Unity.
Port of [break_eternity.js](https://github.com/Patashu/break_eternity.js) to C#.

## Features

- Tetration support up to `10^^1e308` (full break_eternity range).
- `readonly struct TycoonNumber` — value type, 16 bytes, zero-alloc on hot paths.
- IL2CPP and Mono compatible. Burst-safe arithmetic core.
- Bit-exact deterministic across devices (design goal — verify on your CI matrix).
- Short-scale notation: `K, M, B, T, aa, ab, ..., zz, aaa, ...`.
- Binary save (13 bytes/number) + string save round-trip with `break_eternity.js`.
- 8 built-in formatting notations + extensible `INotation` strategy.
- Optional [Cysharp/ZString](https://github.com/Cysharp/ZString) integration for 0-alloc TextMeshPro updates.
- Custom Inspector property drawer.

## Status

> **0.6.1.** Full feature set: arithmetic, power family, hyperops, notation,
> save/load, integrations. Cross-platform CI bit-exact verification still on
> the to-do list — see CHANGELOG for known gaps.

---

## Table of contents

- [Install](#install)
- [Quickstart](#quickstart)
- [Creating numbers](#creating-numbers)
- [Arithmetic](#arithmetic)
- [Comparison](#comparison)
- [Power family](#power-family)
- [Hyperops (tetration et al.)](#hyperops-tetration-et-al)
- [Formatting / display](#formatting--display)
- [Save / Load](#save--load)
  - [Binary](#binary-13-bytes)
  - [String](#string-canonical)
  - [JSON](#json)
  - [Unity built-in serialization](#unity-built-in-serialization)
- [TextMeshPro / ZString (0-alloc UI)](#textmeshpro--zstring-0-alloc-ui)
- [Inspector property drawer](#inspector-property-drawer)
- [Determinism (DetMath)](#determinism-detmath)
- [Performance tips](#performance-tips)
- [Tycoon recipes](#tycoon-recipes)
- [Troubleshooting](#troubleshooting)
- [License](#license)

---

## Install

### Via UPM git URL (recommended)

In **Unity → Window → Package Manager** press **+ → Add package from git URL**
and paste:

```
https://github.com/quanarmy/Q-Core-Tycoon-Number.git
```

Or pin a specific tag / branch:

```
https://github.com/quanarmy/Q-Core-Tycoon-Number.git#v0.6.1
https://github.com/quanarmy/Q-Core-Tycoon-Number.git#main
```

Or edit `Packages/manifest.json` directly:

```json
{
  "dependencies": {
    "com.qcore.tycoonnumber": "https://github.com/quanarmy/Q-Core-Tycoon-Number.git#v0.6.1"
  }
}
```

> **Note**: UPM resolves git packages by cloning to `Library/PackageCache/`.
> Unity has to find `package.json` at the **repo root** — this repo is
> structured exactly that way.

### From a local path

1. Clone or copy the repo somewhere on disk.
2. **Window → Package Manager → + → Install package from disk** → pick the
   `package.json` at the repo root.

### As an embedded package

Drop the repo contents into `Packages/com.qcore.tycoonnumber/` inside your
Unity project. Embedded packages are always editable.

### Optional integrations

| Add-on | Trigger | What you get |
|---|---|---|
| Cysharp ZString | install `com.cysharp.zstring` | 0-alloc string concat for `TycoonNumber` |
| TextMeshPro | install `com.unity.textmeshpro` (and ZString) | 0-alloc `TMP_Text.SetText(in TycoonNumber, ...)` |
| Newtonsoft.Json | install `com.unity.nuget.newtonsoft-json` | `TycoonNumberNewtonsoftConverter` |
| System.Text.Json | install manually + `QCORE_USE_SYSTEM_TEXT_JSON` Scripting Define | `TycoonNumberSystemTextConverter` |

All add-ons are **optional** — the core package compiles cleanly without any.

---

## Quickstart

```csharp
using QCore.Math;

TycoonNumber money = (TycoonNumber)1000;
TycoonNumber bonus = TycoonNumber.Parse("1.5e10");
TycoonNumber total = money * bonus;             // 1.5e13

string ui     = total.ToFormatted();             // "15.00 T"
string saved  = total.ToInvariantString();       // "15000000000000"  (round-trips with break_eternity.js)
double approx = (double)total;                   // 1.5e13 (or ±Infinity if too big)
```

---

## Creating numbers

```csharp
// From primitives — use explicit cast so the compiler flags accidental double drift.
TycoonNumber a = (TycoonNumber)42;            // int → TycoonNumber
TycoonNumber b = (TycoonNumber)1.5;           // double → TycoonNumber
TycoonNumber c = (TycoonNumber)1_000_000_000L; // long → TycoonNumber

// From strings — supports break_eternity.js canonical forms.
TycoonNumber x = TycoonNumber.Parse("123.45");        // layer 0
TycoonNumber y = TycoonNumber.Parse("1.5e308");       // layer 1
TycoonNumber z = TycoonNumber.Parse("1e500");         // layer 1, beyond double range
TycoonNumber w = TycoonNumber.Parse("ee15");          // layer 2 (10^10^15)
TycoonNumber v = TycoonNumber.Parse("(e^7)1.23");     // layer 7 tetration
TycoonNumber u = TycoonNumber.Parse("-Infinity");     // special

// Try-parse for user input.
if (TycoonNumber.TryParse(input, out var n)) { /* ok */ }

// Static singletons (no allocation).
var zero = TycoonNumber.Zero;
var one  = TycoonNumber.One;
var ten  = TycoonNumber.Ten;
var nan  = TycoonNumber.NaN;
var inf  = TycoonNumber.PositiveInfinity;

// Mantissa + exponent (rarely needed; use Parse for "1.5e10" instead).
TycoonNumber m = TycoonNumber.FromMantissaExponent(mantissa: 1.5, exponent: 308);
```

---

## Arithmetic

```csharp
var a = (TycoonNumber)1000;
var b = (TycoonNumber)1.5;

var sum  = a + b;              // operator overloads
var diff = a - b;
var prod = a * b;
var quot = a / b;
var neg  = -a;

// Method form is identical:
var sum2 = a.Add(b);
var rec  = a.Recip();          // 1 / a
var abs  = a.Abs();

// All ops respect IEEE 754:
var nan  = TycoonNumber.PositiveInfinity - TycoonNumber.PositiveInfinity;  // NaN
```

---

## Comparison

```csharp
if (player.Money >= cost) Buy();         // operator overloads

// Method form:
bool equal = a.Eq(b);
bool less  = a.Lt(b);
int  cmp   = a.Cmp(b);                    // -1, 0, +1

// Tolerance compare (use this for accumulated-float-error scenarios):
bool ish  = a.EqTolerance(b);             // default tolerance 1e-7 relative
bool tight = a.EqTolerance(b, (TycoonNumber)1e-12);

// Min / max / clamp — all static, no allocation.
var bigger = TycoonNumber.Max(a, b);
var clamped = a.Clamp(min: TycoonNumber.Zero, max: (TycoonNumber)100);
```

---

## Power family

```csharp
var x = (TycoonNumber)16;

x.Sqrt();                    // 4
x.Cbrt();                    // ~2.52
x.Sqr();                     // 256
x.Cube();                    // 4096

x.Pow((TycoonNumber)10);     // 16^10
x.Pow(0.5);                  // == Sqrt
x.Pow10();                   // 10^16
x.Exp();                     // e^16

x.Ln();                      // log_e
x.Log10();                   // log_10
x.Log2();
x.Log((TycoonNumber)7);      // log base 7

x.Floor();  x.Ceil();  x.Round();  x.Trunc();
x.Mod((TycoonNumber)5);      // floored modulo
```

These work past double range too:

```csharp
TycoonNumber huge = TycoonNumber.Parse("1e500");
TycoonNumber l = huge.Log10();       // 500
TycoonNumber s = huge.Sqrt();        // 1e250
```

---

## Hyperops (tetration et al.)

```csharp
TycoonNumber two = (TycoonNumber)2;
two.Tetrate(3);                       // 2^(2^2) = 16
two.Tetrate(4);                       // 2^16 = 65536
TycoonNumber.FromDouble(10).Tetrate(3);  // 10^(10^10) — layer 2

// Iterated log — inverse of tetration.
TycoonNumber x = TycoonNumber.Parse("ee15");
x.IteratedLog(2, TycoonNumber.Ten);   // log10(log10(x))

// Slog — super-log: how tall a tower of 10s reproduces this value?
TycoonNumber.Parse("ee15").Slog(TycoonNumber.Ten);   // ~3

// Lambert W (principal branch).
((TycoonNumber)System.Math.E).LambertW();   // ~1

// Pentation — iterated tetration. Rarely needed in tycoon.
two.Pentate(3);

// Combinatorics.
((TycoonNumber)100).Factorial();       // 9.33e157
((TycoonNumber)5).Gamma();             // 24
```

---

## Formatting / display

The package ships **8** notation strategies behind a single `INotation` interface.
Pick one globally via `NotationManager.Default`, or pass per-call.

| Notation | Output samples |
|---|---|
| `MixedScientificNotation` (default) | `1.23 K`, `1.23 aa`, `1.23e1500` (auto-fall-back) |
| `StandardNotation` | `1.23 K`, `9.87 aa`, `1.23 zz`, `1.23 aaa` |
| `ScientificNotation` | `1.23e10`, `1.23e500` |
| `EngineeringNotation` | `123.45e6`, `1.23e9` |
| `LetterNotation` | `1.23 a`, `4.56 z`, `7.89 aa` |
| `LogarithmNotation` | `e308.0`, `ee15.5`, `eee10` |
| `EternityNotation` | `(e^7) 1.23` |
| `BlindNotation` | `???` (streamer mode) |

```csharp
var n = TycoonNumber.Parse("1.234e15");

// Default (MixedScientific):
n.ToFormatted();                    // "1.23 aa"

// Pick a specific notation:
n.ToFormatted(StandardNotation.Instance);
n.ToFormatted(ScientificNotation.Instance);

// IFormattable form (works in string interpolation, $"...{n:S}..."):
$"You earned {n:S}!";               // "S" = standard
$"Your highscore is {n:E}";         // "E" = scientific
$"raw save: {n:R}";                 // "R" = canonical round-trip

// Set a global default at game boot (Settings menu → notation picker):
NotationManager.Default = ScientificNotation.Instance;
NotationManager.Default = new StandardNotation(maxTier: 30);   // K..Tg only
NotationManager.Default = new BlindNotation("???");            // streamer mode

// Decimal places:
n.ToFormatted(decimals: 4);         // "1.2340 aa"

// Non-alloc path — write into a stack buffer:
Span<char> buf = stackalloc char[64];
if (n.TryFormat(buf, out int written))
    Debug.Log(new string(buf[..written]));
```

### Custom notations

Implement `INotation` and you're in:

```csharp
public sealed class VietnameseNotation : INotation
{
    static readonly string[] Tier = { "", "Nghìn", "Triệu", "Tỷ", "Nghìn tỷ" };

    public string Format(in TycoonNumber v, int decimals)
    {
        // ... your logic ...
    }
    public bool TryFormat(in TycoonNumber v, int decimals, Span<char> dst, out int written)
    {
        // ... your non-alloc logic ...
    }
}
```

---

## Save / Load

Three persistence formats are supported. They're orthogonal — pick the one
that matches the rest of your save infrastructure, or mix freely.

### Binary (13 bytes)

The most compact form: 1 byte sign + 4 bytes int32 layer + 8 bytes float64 mag,
all little-endian. Use this for the bulk of your save file.

```csharp
using System.IO;

void SaveCharacter(BinaryWriter w, Character c)
{
    c.Money.WriteTo(w);
    c.Income.WriteTo(w);
    c.Multiplier.WriteTo(w);
}

void LoadCharacter(BinaryReader r, Character c)
{
    c.Money      = TycoonNumber.ReadFrom(r);
    c.Income     = TycoonNumber.ReadFrom(r);
    c.Multiplier = TycoonNumber.ReadFrom(r);
}
```

Or with raw `Span<byte>` for ultimate control (e.g. when packing into a custom
binary protocol):

```csharp
const int BinarySize = TycoonNumber.BinarySize;   // 13

byte[] buffer = new byte[BinarySize * 100];
Span<byte> dst = buffer;

for (int i = 0; i < 100; i++)
    numbers[i].WriteTo(dst.Slice(i * BinarySize, BinarySize));

// Read back:
ReadOnlySpan<byte> src = buffer;
for (int i = 0; i < 100; i++)
    numbers[i] = TycoonNumber.ReadFrom(src.Slice(i * BinarySize, BinarySize));
```

**Endianness**: always little-endian, regardless of the host platform — so
saves transfer cleanly between iOS (ARM64), Windows (x64), Android (arm32/64).

### String (canonical)

Round-trips exactly with `break_eternity.js`. Useful for human-readable saves,
debug dumps, cheat codes, leaderboard payloads, etc.

```csharp
string s = number.ToInvariantString();   // "1.5e308", "ee15", "(e^7)1.23"
TycoonNumber n = TycoonNumber.Parse(s);  // exact round-trip
```

Supported parse forms:

| Form | Layer | Example |
|---|---|---|
| `123` / `-1.5` | 0 | plain decimal |
| `1.5e10` / `1e500` | 1 | scientific (any exponent) |
| `ee15` | 2 | tower of 2 e's |
| `eeee5.5` | 4 | tower of N e's, max 5 |
| `(e^7)1.23` | 7 | explicit layer for deep towers |
| `NaN` / `Infinity` / `-Infinity` | — | special |

### JSON

Two converters, opt-in:

```csharp
// --- Newtonsoft.Json (auto-enabled when com.unity.nuget.newtonsoft-json present)
var settings = new Newtonsoft.Json.JsonSerializerSettings
{
    Converters = { new QCore.Math.Json.TycoonNumberNewtonsoftConverter() }
};
string saveJson = Newtonsoft.Json.JsonConvert.SerializeObject(playerState, settings);

// --- System.Text.Json (define QCORE_USE_SYSTEM_TEXT_JSON, install separately)
var opts = new System.Text.Json.JsonSerializerOptions
{
    Converters = { new QCore.Math.Json.TycoonNumberSystemTextConverter() }
};
string saveJson = System.Text.Json.JsonSerializer.Serialize(playerState, opts);
```

Both serialize as a string (`"1.5e10"`, `"ee15"`, ...). Compatible with
break_eternity.js consumers if you ever ship a web port.

### Unity built-in serialization

`TycoonNumber` is `[Serializable]`, so `JsonUtility`, `BinaryFormatter`, the
Unity Inspector, and prefabs all see it natively as three fields (sign, layer,
mag).

```csharp
[Serializable]
public class PlayerState
{
    public TycoonNumber money;
    public TycoonNumber income;
    public TycoonNumber multiplier;
}

string json = JsonUtility.ToJson(state);                  // works
PlayerState restored = JsonUtility.FromJson<PlayerState>(json);
```

> **Warning**: `JsonUtility` produces `{ "_sign":1,"_layer":0,"_mag":1000 }` —
> readable but not round-trip-compatible with break_eternity.js. Use the
> `TycoonNumberNewtonsoftConverter` if cross-platform compatibility matters.

---

## TextMeshPro / ZString (0-alloc UI)

When `Cysharp.ZString` and `TextMeshPro` are both installed, the package adds
extension methods that update labels with **zero allocations per call**:

```csharp
[SerializeField] TMP_Text moneyLabel;
[SerializeField] TMP_Text incomeLabel;

void Update()
{
    moneyLabel.SetText(player.Money,  prefix: "$ ");           // 0 alloc
    incomeLabel.SetText(player.Income, suffix: " /sec");
    
    // Templates with two args:
    statusLabel.SetText("{0} (+{1}/sec)", player.Money, player.Income);
}
```

For comparison, the usual `label.text = number.ToFormatted()` allocates one
string per frame per label — which adds up to GC spikes on mobile when you
have a dashboard of 20+ live labels.

Without ZString, the fallback `number.ToFormatted()` is still fast and
allocates only the final result string (~80 ns).

---

## Inspector property drawer

`TycoonNumber` fields with `[SerializeField]` get a custom inspector in the
Unity Editor:

```
 Money          [ 1.234e500              ] 1.23 aaaa
                  ^ delayed text field      ^ live preview using NotationManager
```

Type a value in the canonical form (`"1e500"`, `"ee15"`, ...) and press Tab —
it parses and writes back. Invalid input logs a warning and leaves the prior
value untouched.

---

## Determinism (DetMath)

For leaderboards / cloud saves where two devices simulating the same actions
must produce the **bit-identical** save state, the package routes every
transcendental (log, exp, pow) through `Internal.DetMath` — a port of Sun's
FDLIBM that uses only IEEE 754 `+ - * / sqrt` and Cody-Waite range reduction.

This means:

- `(TycoonNumber)2.5).Log10() * (TycoonNumber)3` produces the **same bits** on
  iPhone, Pixel, MacBook M1, and Windows desktop given the same inputs.
- Save files will load identically regardless of where they were created.

> **Caveat**: cross-platform CI verification is not yet automated. The
> determinism is by *design*, but you should run the included
> `DetMathBitExactTests` on every target platform you ship to — if any
> divergence appears, [open an issue](#) with the failing inputs.

To regenerate the polynomial coefficients from a 60-digit mpmath reference
(only needed if you switch reference algorithm):

```bash
cd Tools/gen_coeffs
python3 -m venv .venv && source .venv/bin/activate
pip install mpmath
python3 gen_coeffs.py > ../../Runtime/Internal/DetMathCoeffs.cs
```

---

## Performance tips

1. **Pass `in TycoonNumber` for hot paths** to avoid struct copies:
   ```csharp
   void DealDamage(in TycoonNumber dmg) { player.HP -= dmg; }
   ```

2. **Cache repeatedly-used values** rather than re-`Parse`-ing strings:
   ```csharp
   static readonly TycoonNumber Two = (TycoonNumber)2;
   ```

3. **Use `TryFormat(Span<char>)` in render loops**:
   ```csharp
   Span<char> buf = stackalloc char[64];
   if (n.TryFormat(buf, out int len)) myLabel.SetText(buf[..len]);
   ```

4. **Reach for ZString integration** for any UI text that updates every frame.

5. **Don't mix `double` into hot calculations** — even small `* 1.5f` lookups
   can leak precision once values cross 1e15. Cast deliberately.

6. **Avoid `Tetrate` in hot paths** — it's the slowest op (table lookup +
   loop). Cache the result if it's a stable progression curve.

---

## Tycoon recipes

### Income tick — accumulating money over time

```csharp
TycoonNumber money;
TycoonNumber incomePerSecond;
TycoonNumber multiplier = TycoonNumber.One;

void Update()
{
    money += (TycoonNumber)Time.deltaTime * incomePerSecond * multiplier;
}
```

### Offline progress — replay N seconds at once

```csharp
void ApplyOfflineProgress(double secondsAway)
{
    TycoonNumber gain = (TycoonNumber)secondsAway * incomePerSecond * multiplier;
    money += gain;
}
```

### Cost scaling — exponential price curve

```csharp
TycoonNumber GetCost(int level)
    => baseCost * ((TycoonNumber)1.15).Pow((TycoonNumber)level);
```

### Prestige — soft-reset with permanent multiplier

```csharp
void Prestige()
{
    // Prestige points = sqrt(money / 1e10) — typical idle game curve.
    TycoonNumber points = (money / TycoonNumber.Parse("1e10")).Sqrt();
    permanentMultiplier += points;

    money  = TycoonNumber.Zero;
    income = baseIncome;
}
```

### Save the entire player state

```csharp
[Serializable]
public class PlayerState
{
    public int    version;
    public TycoonNumber money;
    public TycoonNumber income;
    public TycoonNumber multiplier;
    public TycoonNumber prestigePoints;
}

void Save(PlayerState s, string path)
{
    using var fs = File.Create(path);
    using var w  = new BinaryWriter(fs);
    w.Write((byte)1);                // version header
    s.money         .WriteTo(w);     // 13 bytes each
    s.income        .WriteTo(w);
    s.multiplier    .WriteTo(w);
    s.prestigePoints.WriteTo(w);
}

PlayerState Load(string path)
{
    using var fs = File.OpenRead(path);
    using var r  = new BinaryReader(fs);
    byte ver = r.ReadByte();
    if (ver != 1) throw new System.Exception("save format mismatch");
    return new PlayerState
    {
        money          = TycoonNumber.ReadFrom(r),
        income         = TycoonNumber.ReadFrom(r),
        multiplier     = TycoonNumber.ReadFrom(r),
        prestigePoints = TycoonNumber.ReadFrom(r),
    };
}
```

Total save size: **1 byte header + 4 × 13 = 53 bytes** for the whole player.

### Cheat-resistant cloud save

Combine binary save with HMAC for a tamper-evident payload:

```csharp
byte[] BuildSavePayload(PlayerState s, byte[] hmacKey)
{
    using var ms = new MemoryStream();
    using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
    {
        w.Write((byte)1);
        s.money.WriteTo(w);
        s.income.WriteTo(w);
        // ...
    }
    byte[] payload = ms.ToArray();
    byte[] mac = new System.Security.Cryptography.HMACSHA256(hmacKey).ComputeHash(payload);

    // Concat: [payload | mac]
    byte[] result = new byte[payload.Length + mac.Length];
    System.Array.Copy(payload, 0, result, 0,                payload.Length);
    System.Array.Copy(mac,     0, result, payload.Length,   mac.Length);
    return result;
}
```

---

## Troubleshooting

### `error CS0234: 'Json' does not exist in 'System.Text'`
Your project is trying to compile `TycoonNumberSystemTextConverter` without
the System.Text.Json assembly available. Either install System.Text.Json (via
NuGetForUnity) or simply do **not** define `QCORE_USE_SYSTEM_TEXT_JSON` —
without that symbol the file compiles to nothing.

### Burst: `Failed to resolve assembly: 'QCore.Math.Editor'`
This was a packaging issue (the Editor asmdef was auto-referenced) fixed in
0.6.1. If you still see it after upgrading, delete `Library/ScriptAssemblies/`
and re-import the package.

### `Cannot parse '...'` from `TycoonNumber.Parse`
The string is not a recognized form. See [String (canonical)](#string-canonical)
for the supported syntax. Always use `TryParse` for user input — `Parse`
throws on malformed input.

### Numbers diverge between iOS and Android after long play sessions
Verify that the affected math goes through `DetMath` (not `System.Math`).
If you wrote your own math helpers using `Math.Log10` etc., they're
non-deterministic across platforms — replace with `DetMath.Log10`.

### `JsonUtility.ToJson` produces `{ "_sign":..., "_layer":... }` not `"1.5e10"`
That's expected — Unity's `JsonUtility` is field-based and can't use custom
converters. For round-trippable JSON use `TycoonNumberNewtonsoftConverter`.

---

## License

MIT.  Derivative work of `break_eternity.js` (also MIT) by Patashu.
DetMath internals derived from FDLIBM (Sun Microsystems, public-domain).
