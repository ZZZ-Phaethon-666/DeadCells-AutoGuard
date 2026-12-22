namespace AutoGuard
{
    /// <summary>
    /// Values of the integer tags the game puts on AttackData.
    /// The names are ours; the meaning was derived from where the game sets and tests each tag.
    /// </summary>
    internal static class AttackTags
    {
        /// <summary>Always lands (fatal falls).</summary>
        public const int Forced = 3;
        /// <summary>Shields cannot block it.</summary>
        public const int Unblockable = 7;
        /// <summary>Force-field style protection does not apply.</summary>
        public const int IgnoreGlobalShield = 8;
        /// <summary>Dodge-roll invulnerability does not apply.</summary>
        public const int Undodgeable = 9;
        /// <summary>Dealt by a level trap.</summary>
        public const int Trap = 19;
        /// <summary>Tick of poison, bleeding, fire...</summary>
        public const int DamageOverTime = 29;
    }
}
