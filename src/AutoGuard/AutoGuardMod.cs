using dc;
using dc.en;
using dc.tool.atk;
using dc.tool.atk.atkTargets;
using dc.tool.mainSkills;
using dc.tool.weap;
using HaxeProxy.Runtime;
using ModCore.Events.Interfaces.Game.Hero;
using ModCore.Mods;
using ModCore.Modules;

namespace AutoGuard
{
    public partial class AutoGuardMod(ModInfo info) : ModBase(info),
        IOnHeroUpdate
    {
        private const int RollLengthInTiles = 6;
        private const int MaxDropInTiles = 2;

        private bool rollRequested;

        public override void Initialize()
        {
            Hook_HeroAttackTarget.updateHitResult += OnUpdateHitResult;
            Logger.Information("AutoGuard {version} ready", Info.Version);
        }

        /// <summary>
        /// The game asks here how an attack on the player ends: Normal, Critical, Partial, Block or Miss.
        /// Everything that follows (damage, counter-attack, effects, sounds) is driven by that answer.
        /// </summary>
        private HitResult OnUpdateHitResult(Hook_HeroAttackTarget.orig_updateHitResult orig,
            HeroAttackTarget self, HitResult hitResult, AttackData atk)
        {
            var result = orig(self, hitResult, atk);

            // Already parried or dodged by the player.
            if (result.Index is HitResult.Indexes.Block or HitResult.Indexes.Miss)
            {
                return result;
            }

            if (Game.Instance.HeroInstance is not { } hero || !IsAvoidable(atk, hero))
            {
                return result;
            }

            var config = AutoGuardConfig.Instance.Value;

            if (config.AutoParry && TryParry(hero, atk))
            {
                return new HitResult.Block();
            }

            if (config.AutoDodge)
            {
                rollRequested = config.RollOnDodge;
                return new HitResult.Miss();
            }

            return result;
        }

        /// <summary>Filters out damage that is not an attack: self-damage, ticks, falls, lava.</summary>
        private static bool IsAvoidable(AttackData atk, Hero hero)
        {
            if (atk.hasTag(AttackTags.Forced) || atk.hasTag(AttackTags.DamageOverTime))
            {
                return false;
            }

            var source = atk.source;
            if (source is null)
            {
                return !atk.hasTag(AttackTags.Undodgeable);
            }
            if (source.__uid == hero.__uid)
            {
                return false;
            }

            var isLava = atk.hasTag(AttackTags.Trap) && atk.hasTag(AttackTags.IgnoreGlobalShield);
            return !isLava;
        }

        /// <summary>
        /// Puts the hero in the state a well-timed parry would have: facing the attack, with the
        /// equipped shield registered as the one that parried. Returning Block afterwards makes the
        /// shield run its own native parry (stun, counter-attack, projectile reflection, affixes).
        /// </summary>
        private static bool TryParry(Hero hero, AttackData atk)
        {
            if (atk.hasTag(AttackTags.Unblockable) || hero.isUnconscious())
            {
                return false;
            }

            var attacker = atk.carrier ?? atk.source;
            if (attacker is null)
            {
                return false;
            }

            if (hero.weaponsManager.findInMain(BaseShield.Class) is not BaseShield shield)
            {
                return false;
            }

            var offset = attacker.cx + attacker.xr - (hero.cx + hero.xr);
            if (offset != 0)
            {
                hero.dir = offset > 0 ? 1 : -1;
            }
            hero.lastParryShield = shield;
            return true;
        }

        /// <summary>
        /// The roll starts here, one update after the hit, because starting it changes the hero's
        /// status effects while the game is still iterating over them to resolve the attack.
        /// </summary>
        void IOnHeroUpdate.OnHeroUpdate(double dt)
        {
            if (!rollRequested)
            {
                return;
            }
            rollRequested = false;

            if (Game.Instance.HeroInstance is not { } hero)
            {
                return;
            }

            if (!CanRollTowards(hero, hero.dir))
            {
                if (!CanRollTowards(hero, -hero.dir))
                {
                    return;
                }
                hero.dir = -hero.dir;
            }

            // prepare() applies the game's own rules (cooldown, locked controls, cutscenes).
            hero.mainSkillsManager.getEnabledMainSkill(DodgeRoll.Class)?.prepare();
        }

        /// <summary>False when rolling that way would throw the hero off a ledge.</summary>
        private static bool CanRollTowards(Hero hero, int dir)
        {
            if (hero._level?.map is not { } map)
            {
                return false;
            }

            var ground = map.getGroundY(hero.cx, hero.cy);
            for (var i = 1; i <= RollLengthInTiles; i++)
            {
                if (map.getGroundY(hero.cx + dir * i, hero.cy) - ground > MaxDropInTiles)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
