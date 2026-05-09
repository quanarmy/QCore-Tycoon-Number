using System;

namespace QCore.Math
{
    /// <summary>
    /// Centralized choice of formatting notation across a game session.
    /// Hook this up to the player's settings menu so all
    /// <c>TycoonNumber.ToFormatted()</c> calls reflect the user's choice
    /// immediately without re-allocating notation instances.
    /// </summary>
    public static class NotationManager
    {
        /// <summary>The notation used by <c>TycoonNumber.ToFormatted()</c>
        /// and the optional ZString integration. Defaults to
        /// <see cref="MixedScientificNotation.Instance"/>.</summary>
        public static INotation Default { get; set; } = MixedScientificNotation.Instance;
    }
}
