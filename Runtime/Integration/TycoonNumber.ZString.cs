// MOVED in 0.6.2 → Runtime/Integration/ZString/TycoonNumber.ZString.cs
//
// This file is intentionally empty. The ZString integration now lives in
// its own assembly definition (QCore.Math.Integration.ZString.asmdef) so
// that the assembly reference to ZString is conditional on the package
// actually being installed — which the previous `versionDefines`-only
// pattern could NOT do (it sets a symbol but doesn't add a reference).
