using System.Collections.Generic;

namespace NightSwarm
{
    /// <summary>Data satu run (satu malam). Dibuat ulang setiap kali pemain masuk hutan.</summary>
    public class RunState
    {
        public static RunState Current = new RunState();

        public Blessing blessing = Blessing.None;
        public float time;
        public int kills;
        public int level = 1;
        public int xp;
        public bool bossKilled;
        public bool won;
        public readonly Dictionary<WeaponId, int> weapons = new Dictionary<WeaponId, int>();
        public readonly Dictionary<PassiveId, int> passives = new Dictionary<PassiveId, int>();
        public readonly List<string> pickedLog = new List<string>();

        public int Weapon(WeaponId w) => weapons.TryGetValue(w, out var l) ? l : 0;
        public int Passive(PassiveId p) => passives.TryGetValue(p, out var l) ? l : 0;

        public float DamageMult => 1f + 0.1f * Passive(PassiveId.Might) + (blessing == Blessing.Might ? 0.15f : 0f);
        public float CooldownMult => 1f - 0.06f * Passive(PassiveId.Haste);
        public float SpeedMult => 1f + 0.08f * Passive(PassiveId.Swift);
        public float MagnetMult => (1f + 0.3f * Passive(PassiveId.Magnet)) * (blessing == Blessing.Magnet ? 1.5f : 1f);
        public float MaxHp => GameData.PlayerMaxHp + 20f * Passive(PassiveId.Heart) + (blessing == Blessing.Heart ? 30f : 0f);

        public static void StartNew(Blessing b)
        {
            Current = new RunState { blessing = b };
            Current.weapons[WeaponId.Sword] = 1; // senjata awal Brann (GDD 8.1)
        }
    }
}
