using dc;
using dc.en;
using dc.tool;
using dc.tool.atk;
using dc.tool.mainSkills;
using dc.tool.weap;
using Hashlink.Proxy;
using HaxeProxy.Runtime;
using ModCore.Events.Interfaces.Game;
using ModCore.Mods;
using ModCore.Utilities;
using System.Collections;
using Game = ModCore.Modules.Game;

namespace AutoGuard.SelfTest
{
    /// <summary>
    /// Starts a new game by itself, attacks the hero in every way that matters and logs the outcome.
    /// Run it only on a separate copy of the game: it overwrites the save slot.
    /// </summary>
    public class SelfTestMod(ModInfo info) : ModBase(info), IOnFrameUpdate
    {
        private static readonly string[][] Waves =
        [
            ["Zombie", "Zombie", "Runner"],
            ["Archer", "Archer", "CrossbowMan"],
            ["Grenader", "Bomber", "ClusterGrenader"],
            ["Shield", "Ninja", "Duelist"],
            ["Fly", "BatDasher", "BatKamikaze"],
            ["Lancer", "CastleKnight", "Samurai"],
            ["DeathMage", "Mage360", "OrbLauncher"],
            ["Hammer", "Golem", "AxeThrower"],
            ["Scorpio", "Spinner", "Hooker"],
        ];

        /// <summary>Comma-separated boss levels (e.g. "Bridge,Throne") to visit instead of the regular checks.</summary>
        private static readonly string[] BossLevels =
            Environment.GetEnvironmentVariable("AUTOGUARD_TEST_BOSS")?.Split(',') ?? [];

        private IEnumerator? script;
        private double wait;
        private int damageEvents, blocks, misses, rolls, hardLandings;
        private string phase = "boot";
        private readonly HashSet<string> leaks = [], logged = [];

        public override void Initialize()
        {
            dc.en.Hook_Hero.onDamage += (orig, self, a) =>
            {
                damageEvents++;
                leaks.Add($"{phase}: {Describe(a)}");
                orig(self, a);
            };
            dc.tool.atk.Hook__AttackUtils.hit += (orig, atk, target) =>
            {
                orig(atk, target);
                if (target is Hero)
                {
                    Trace($"attack by {atk.source?.GetType().Name} -> {atk.hitResult.Index}");
                    if (atk.hitResult.Index == HitResult.Indexes.Block) blocks++;
                    if (atk.hitResult.Index == HitResult.Indexes.Miss) misses++;
                }
            };
            dc.en.Hook_Hero.landStun += (orig, self, sec, stun) => { hardLandings++; orig(self, sec, stun); };
            dc.en.Hook_Hero.setAffectS += (orig, self, id, sec, val, ignoreResist) =>
            {
                if (id is 8 or 46 && logged.Add(phase))
                {
                    Logger.Information("[TEST] stun | affect {id} for {s}s during {p}", id, sec, phase);
                }
                orig(self, id, sec, val, ignoreResist);
            };
            Hook_DodgeRoll.onStart += (orig, self) => { rolls++; Trace($"roll dir={Hero.dir}"); orig(self); };
            dc.en.Hook_Hero.bump += (orig, self, dx, dy, ignoreResist) => { Trace($"bump {dx:0.00},{dy:0.00}"); orig(self, dx, dy, ignoreResist); };
            dc.en.Hook_Hero.onFatalFallStart += (orig, self, delay) =>
            {
                Trace("fatal fall");
                if (logged.Add("fall " + phase)) Logger.Information("[TEST]   before the fall: {t}", string.Join(" | ", trace));
                orig(self, delay);
            };
        }

        void IOnFrameUpdate.OnFrameUpdate(double dt)
        {
            if ((wait -= dt) > 0) return;
            script ??= Run();
            try
            {
                if (script.MoveNext()) wait = script.Current is double s ? s : 0;
                else wait = double.MaxValue;
            }
            catch (Exception e)
            {
                Logger.Error(e, "[TEST] aborted in {phase}", phase);
                Finish();
                wait = double.MaxValue;
            }
        }

        private IEnumerator Run()
        {
            while (dc.Main.Class.ME is null) yield return 1.0;
            yield return 8.0;
            if (Environment.GetEnvironmentVariable("AUTOGUARD_TEST_MENU") is not null)
            {
                if (Environment.GetEnvironmentVariable("AUTOGUARD_TEST_LANG") is { } lang)
                {
                    dc.Main.Class.ME.options.lang = lang.AsHaxeString();
                    dc.Main.Class.ME.options.applyLang();
                    yield return 1.0;
                }
                var options = new dc.ui.Options(null, null, null);
                yield return 1.0;
                ModCore.Modules.MenuModule.Instance.SetSection(new AutoGuardMod(Info));
                Logger.Information("[TEST] menu open, language {l}", dc.Lang.Class.LANG);
                yield break;
            }
            dc.Main.Class.ME.options.skipCinematics = BossLevels.Length > 0;
            phase = "launch";
            Logger.Information("[TEST] launching a new game");
            dc.Main.Class.ME.launchGame(new LaunchMode.NewGame(false, false), null, null);

            while (Game.Instance.HeroInstance?._level is null) yield return 0.5;
            for (var i = 0; i < 60 && Hero._level.game.hasCinematic(); i++) yield return 0.5;
            yield return 2.0;
            Logger.Information("[TEST] in game, life {life}/{max}, cinematic {c}", Hero.life, Hero.maxLife, Hero._level.game.hasCinematic());

            Hero.maxLife = 100000;
            var cfg = AutoGuardConfig.Instance.Value;
            if (BossLevels.Length > 0)
            {
                foreach (var level in BossLevels)
                {
                    var fight = FightBoss(level);
                    while (fight.MoveNext()) yield return fight.Current;
                }
                Finish();
                yield break;
            }
            var mob = Spawn("Zombie", 2);
            yield return 0.5;

            // 1. Without the mod's help the simulated attack must hurt, or the other checks prove nothing.
            cfg.AutoParry = cfg.AutoDodge = false;
            Check("baseline: attack hurts when everything is off", () => Attack(mob, 20), damaged: true);

            // 2. No shield: everything is dodged.
            cfg.AutoParry = cfg.AutoDodge = cfg.RollOnDodge = true;
            RemoveShield();
            yield return 0.5;
            rolls = 0;
            Check("no shield: normal attacks miss", () => Attack(mob, 100), damaged: false, wantMisses: 100);
            yield return 0.5;
            Logger.Information("[TEST] {r} | dodge performs a real roll (rolls={n})", rolls > 0 ? "PASS" : "FAIL", rolls);

            // 3. Shield equipped.
            GiveShield();
            yield return 1.0;
            for (var i = 0; i < 100 && Hero.isUnconscious(); i++) yield return 0.1;
            Logger.Information("[TEST] shield equipped: {s}", Hero.weaponsManager.findInMain(BaseShield.Class) is BaseShield);
            var mobLife = mob.life;
            Check("shield: normal attacks are parried", () => Attack(mob, 100), damaged: false, wantBlocks: 100);
            Logger.Information("[TEST] INFO | attacker life {a} -> {b} (native counter-attack)", mobLife, mob.life);
            if (mob.life <= 0 || mob.destroyed) { mob = Spawn("Zombie", 2); yield return 0.5; }
            Check("shield: attacks from behind are parried", () => { Hero.dir = -Hero.dir; Attack(mob, 1); }, damaged: false, wantBlocks: 1);
            if (mob.life <= 0 || mob.destroyed) { mob = Spawn("Zombie", 2); yield return 0.5; }
            Check("unblockable attacks are dodged", () => Attack(mob, 50, 7), damaged: false, wantMisses: 50);
            Check("unblockable + undodgeable attacks are dodged", () => Attack(mob, 50, 7, 9), damaged: false, wantMisses: 50);

            // 4. Things that are meant to go through.
            Check("damage over time still hurts", () =>
            {
                var a = AttackUtils.Class.createFromDot.Invoke(Hero, 10, new DamageType.Poison());
                AttackUtils.Class.hit.Invoke(a, Hero);
            }, damaged: true);
            cfg.AutoDodge = false;
            Check("dodge off: unblockable attacks hurt", () => Attack(mob, 5, 7), damaged: true);
            cfg.AutoDodge = true;

            // 5. Real enemies.
            var arena = FindFlatGround();
            Logger.Information("[TEST] fighting at {arena}", arena);
            foreach (var shielded in new[] { true, false })
            {
                // Two copies of the game can share the work: AUTOGUARD_TEST_SHIELD=True / False.
                if (Environment.GetEnvironmentVariable("AUTOGUARD_TEST_SHIELD") is { } only && only != shielded.ToString()) continue;
                if (shielded) GiveShield(); else RemoveShield();
                foreach (var wave in Waves)
                {
                    KillMobs();
                    Hero.setPosCase(arena.x, arena.y, null, null);
                    BeginWave($"{(shielded ? "shield" : "no shield")} vs {string.Join("+", wave)}");
                    for (var i = 0; i < wave.Length; i++) TrySpawn(wave[i], i % 2 == 0 ? 3 + i : -3 - i);
                    yield return 5.0;
                    EndWave();
                }
            }
            Finish();
        }

        /// <summary>Nearest spot with enough level ground for a fight, so that enemies do not fall off.</summary>
        private static (int x, int y) FindFlatGround()
        {
            const int half = 9;
            var map = Hero._level.map;
            (int x, int y)? best = null;
            var bestDistance = int.MaxValue;
            for (var y = 6; y < map.hei - 2; y++)
            {
                for (var x = half + 2; x < map.wid - half - 2; x++)
                {
                    var distance = System.Math.Abs(x - Hero.cx) + System.Math.Abs(y - Hero.cy);
                    if (distance >= bestDistance || !map.checkCollRect(x - half, y - 4, half * 2 + 1, 5, false)) continue;
                    if (Enumerable.Range(x - half, half * 2 + 1).Any(i => map.getGroundY(i, y) != y)) continue;
                    best = (x, y);
                    bestDistance = distance;
                }
            }
            return best ?? throw new InvalidOperationException("This level has no flat ground to fight on.");
        }

        private IEnumerator FightBoss(string levelId)
        {
            phase = "loading " + levelId;
            var before = Hero._level;
            dc.cine.LevelTransition.Class.@goto.Invoke(levelId.AsHaxeString());
            for (var i = 0; i < 60 && (Game.Instance.HeroInstance?._level is null || Hero._level == before); i++) yield return 0.5;
            yield return 3.0;
            for (var i = 0; i < 40 && Hero._level.boss is null; i++) yield return 0.25;
            if (Hero._level.boss is not { } boss)
            {
                Logger.Information("[TEST] IDLE | no boss in {level}", levelId);
                yield break;
            }
            var name = $"{levelId}/{boss.GetType().Name}";

            var triggers = new List<dc.en.inter.HiddenTrigger>();
            for (var i = 0; i < Hero._level.entities.length; i++)
            {
                if ((Hero._level.entities.array[i] as HashlinkObj)?.AsHaxe() is dc.en.inter.HiddenTrigger t) triggers.Add(t);
            }

            // Walking into the arena starts the intro, which starts the fight.
            foreach (var t in triggers.Where(t => !t.used))
            {
                var id = t.genericEventId?.ToString();
                Logger.Information("[TEST]   trigger {id}", id);
                if (id?.StartsWith("room") != true) continue;
                Hero.setPosCase(t.cx, t.cy, null, null);
                yield return 0.5;
                if (!t.used) t.trigger(Hero);
            }
            for (var i = 0; i < 45 && (Hero._level.game.hasCinematic() || !boss.combatStarted()); i++)
            {
                yield return 1.0;
                // Dialogues wait for a key press.
                if (Hero._level.game.curCine is { destroyed: false } cine)
                {
                    cine.closeAllSays();
                    cine.signal(null);
                }
            }
            if (!boss.combatStarted()) boss.setReady();
            Logger.Information("[TEST]   {name}: combat started={c} cinematic={d}", name, boss.combatStarted(), Hero._level.game.hasCinematic());
            foreach (var shielded in new[] { true, false })
            {
                if (shielded) GiveShield(); else RemoveShield();
                BeginWave($"{(shielded ? "shield" : "no shield")} vs {name}");
                // Mama Tick and the Giant wait for the first blow.
                AttackUtils.Class.hit.Invoke(AttackUtils.Class.createFromHero.Invoke(Hero, 10, null), boss);
                for (var i = 0; i < 20; i++)
                {
                    if (boss.destroyed || boss.life <= 0) break;
                    boss.life = boss.maxLife;
                    // Stay within reach, or the boss never attacks.
                    if (System.Math.Abs(boss.cx - Hero.cx) > 8 && !Hero._level.game.hasCinematic())
                    {
                        // The boss may stand at the edge of the arena: pick the side that has ground.
                        var ground = Hero._level.map.getGroundY(boss.cx, boss.cy);
                        var side = System.Math.Abs(Hero._level.map.getGroundY(boss.cx - 4, boss.cy) - ground) <= 1 ? -4 : 4;
                        Trace($"test teleports next to the boss at {boss.cx},{boss.cy}");
                        Hero.setPosCase(boss.cx + side, boss.cy, null, null);
                    }
                    yield return 0.5;
                }
                EndWave();
            }
        }

        private readonly Queue<string> trace = new();

        private void Trace(string what)
        {
            trace.Enqueue($"{DateTime.Now:ss.fff} @{Hero.cx},{Hero.cy} {what}");
            if (trace.Count > 14) trace.Dequeue();
        }

        private void BeginWave(string name)
        {
            phase = name;
            damageEvents = blocks = misses = hardLandings = 0;
            leaks.Clear();
            Hero.maxLife = 100000;
            Hero.life = Hero.maxLife;
        }

        private void EndWave()
        {
            Logger.Information("[TEST] {r} | {phase}: blocks={b} misses={m} hits taken={d} hard landings={h}",
                damageEvents > 0 ? "LEAK" : blocks + misses == 0 ? "IDLE" : "PASS", phase, blocks, misses, damageEvents, hardLandings);
            foreach (var l in leaks) Logger.Information("[TEST]   leak {l}", l);
        }

        private static Hero Hero => Game.Instance.HeroInstance!;
        private readonly List<Mob> spawned = [];

        private Mob Spawn(string id, int dx)
        {
            var tier = 1;
            var m = Mob.Class.create.Invoke(id.AsHaxeString(), Hero._level, Hero.cx + dx, Hero.cy - 1, 1, new Ref<int>(ref tier));
            m.init();
            spawned.Add(m);
            return m;
        }

        private void TrySpawn(string id, int dx)
        {
            try { Spawn(id, dx); }
            catch (Exception e) { Logger.Information("[TEST]   cannot spawn {id}: {e}", id, e.Message); }
        }

        private void KillMobs()
        {
            foreach (var m in spawned) if (!m.destroyed) m.destroy();
            spawned.Clear();
        }

        private static void Attack(Mob mob, int times, params int[] tags)
        {
            for (var i = 0; i < times; i++)
            {
                var a = AttackUtils.Class.createFromMob.Invoke(mob, 10, null);
                foreach (var t in tags) a.addTag(t);
                AttackUtils.Class.hit.Invoke(a, Hero);
            }
        }

        private void Check(string name, Action act, bool damaged, int? wantBlocks = null, int? wantMisses = null)
        {
            phase = name;
            Hero.maxLife = 100000;
            Hero.life = Hero.maxLife;
            Logger.Information("[TEST] state | dodging={a} unconscious={b} shield={c} mainWeapons={d}", Hero.hasAffect(3),
                Hero.isUnconscious(), Hero.weaponsManager.findInMain(BaseShield.Class) is BaseShield, Hero.weaponsManager.mainWeapons.length);
            damageEvents = blocks = misses = 0;
            act();
            var ok = damageEvents > 0 == damaged && (wantBlocks ?? blocks) == blocks && (wantMisses ?? misses) == misses;
            Logger.Information("[TEST] {r} | {name}: blocks={b} misses={m} hits taken={d} life={l}",
                ok ? "PASS" : "FAIL", name, blocks, misses, damageEvents, Hero.life);
        }

        private static void GiveShield()
        {
            Hero.inventory.removeAllEquipments();
            var item = new InventItem(new InventItemKind.Weapon("StartShield".AsHaxeString()));
            Hero.inventory.add(item);
            Hero.inventory.equip(item);
            RefreshWeapons();
        }

        private static void RemoveShield()
        {
            Hero.inventory.removeAllEquipments();
            RefreshWeapons();
        }

        private static void RefreshWeapons()
        {
            Hero.onEquipedItemsChange(Ref<bool>.Null, Ref<bool>.Null, Ref<bool>.Null);
        }

        private static string Describe(AttackData a)
        {
            var tags = Enumerable.Range(0, 31).Where(a.hasTag);
            return $"source={a.source?.GetType().Name ?? "none"} carrier={a.carrier?.GetType().Name ?? "none"} " +
                $"result={a.hitResult.Index} type={a.dmgType.Index} tags=[{string.Join(",", tags)}] dmg={a.finalDmg}";
        }

        private void Finish() => Logger.Information("[TEST] DONE");
    }
}
