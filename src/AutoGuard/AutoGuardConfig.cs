using ModCore.Storage;

namespace AutoGuard
{
    public class AutoGuardConfig
    {
        public static Config<AutoGuardConfig> Instance { get; } = new("AutoGuard");

        /// <summary>Perfect-parry every blockable attack while a shield is equipped.</summary>
        public bool AutoParry { get; set; } = true;

        /// <summary>Make every attack that was not parried miss.</summary>
        public bool AutoDodge { get; set; } = true;

        /// <summary>Also perform a real dodge roll when an attack is dodged.</summary>
        public bool RollOnDodge { get; set; } = true;
    }
}
