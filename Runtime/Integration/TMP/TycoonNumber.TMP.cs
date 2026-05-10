// TextMeshPro integration. Compiles only when both ZString and TMP are
// installed (TMP's SetText(StringBuilder) overload is what makes 0-alloc
// label updates possible). Gating happens at the asmdef level via
// defineConstraints — see QCore.Math.Integration.TMP.asmdef.

using Cysharp.Text;
using TMPro;

namespace QCore.Math
{
    public static class TycoonNumberTmpExtensions
    {
        /// <summary>
        /// Set TMP text from a TycoonNumber with optional prefix / suffix.
        /// 0 alloc per call — perfect for tycoon labels updated every tick.
        /// </summary>
        /// <example>
        /// <code>
        /// // In your game loop:
        /// moneyLabel.SetText(player.Money, prefix: "$ ");
        /// incomeLabel.SetText(player.Income, suffix: " /sec");
        /// </code>
        /// </example>
        public static void SetText(this TMP_Text label,
                                   in TycoonNumber n,
                                   string prefix = null,
                                   string suffix = null,
                                   INotation notation = null,
                                   int decimals = 2)
        {
            // try/finally rather than `using var` because the builder must
            // be passed by ref to AppendTo (CS1657 forbids ref on using vars).
            var sb = ZString.CreateStringBuilder();
            try
            {
                if (prefix != null) sb.Append(prefix);
                n.AppendTo(ref sb, notation, decimals);
                if (suffix != null) sb.Append(suffix);
                label.SetText(sb);
            }
            finally
            {
                sb.Dispose();
            }
        }

        /// <summary>
        /// Set TMP text from two TycoonNumbers (e.g. money + income).
        /// </summary>
        public static void SetText(this TMP_Text label,
                                   string template,        // e.g. "{0} (+{1}/sec)"
                                   in TycoonNumber arg0,
                                   in TycoonNumber arg1,
                                   INotation notation = null,
                                   int decimals = 2)
        {
            var sb = ZString.CreateStringBuilder();
            try
            {
                int i = 0;
                while (i < template.Length)
                {
                    if (i + 2 < template.Length && template[i] == '{' && template[i + 2] == '}')
                    {
                        if (template[i + 1] == '0') arg0.AppendTo(ref sb, notation, decimals);
                        else if (template[i + 1] == '1') arg1.AppendTo(ref sb, notation, decimals);
                        else sb.Append(template[i]);
                        i += 3;
                    }
                    else
                    {
                        sb.Append(template[i++]);
                    }
                }
                label.SetText(sb);
            }
            finally
            {
                sb.Dispose();
            }
        }
    }
}
