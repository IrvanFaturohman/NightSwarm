using UnityEngine;

namespace NightSwarm
{
    public enum WeaponId { Sword, Arrow, Lightning, Thorns }
    public enum PassiveId { Might, Haste, Heart, Swift, Magnet }
    public enum EnemyKind { Slime, Bat, Skeleton, SlimeKing }
    public enum Blessing { None, Heart, Might, Magnet }

    public struct EnemyStats
    {
        public float hp, speed, damage, radius;
        public int xp;
        public string sprite;
    }

    /// <summary>
    /// Semua angka balancing ada di sini (diturunkan dari GDD v0.1 bagian 7, disesuaikan untuk
    /// vertical slice 5 menit). Ubah angka di sini tanpa menyentuh logika.
    /// </summary>
    public static class GameData
    {
        // --- Run ---
        public const float RunLength = 300f;   // fajar di 5:00
        public const float BossTime = 180f;    // Raja Slime muncul di 3:00
        public const int MaxItemLevel = 5;
        public const int MaxWeapons = 4;
        public const int MaxEnemies = 170;

        // --- Pemain ---
        public const float PlayerMaxHp = 100f;
        public const float PlayerSpeed = 4.2f;
        public const float PickupRadius = 1.6f;
        public const float DashDistance = 3.2f;
        public const float DashDuration = 0.16f;
        public const float DashInvuln = 0.3f;
        public const float DashCooldown = 2.5f;

        /// <summary>XP dari level L ke L+1 (GDD: 5 + 8(L-1), dipercepat untuk run 5 menit).</summary>
        public static int XpToNext(int level) => 5 + 6 * (level - 1);

        /// <summary>Spawn per detik pada detik ke-t.</summary>
        public static float SpawnRate(float t) => 0.8f + t * 0.022f;

        public static float EnemyHpScale(float t) => 1f + 0.15f * (t / 60f);

        public static EnemyKind RollEnemy(float t)
        {
            float r = Random.value;
            if (t < 60f) return r < 0.7f ? EnemyKind.Slime : EnemyKind.Bat;
            if (t < 150f) return r < 0.5f ? EnemyKind.Slime : (r < 0.8f ? EnemyKind.Bat : EnemyKind.Skeleton);
            return r < 0.35f ? EnemyKind.Slime : (r < 0.65f ? EnemyKind.Bat : EnemyKind.Skeleton);
        }

        public static EnemyStats Enemy(EnemyKind k)
        {
            switch (k)
            {
                case EnemyKind.Slime: return new EnemyStats { hp = 10, speed = 2.0f, damage = 5, xp = 1, radius = 0.32f, sprite = "Enemies/slime" };
                case EnemyKind.Bat: return new EnemyStats { hp = 6, speed = 3.1f, damage = 4, xp = 1, radius = 0.3f, sprite = "Enemies/bat" };
                case EnemyKind.Skeleton: return new EnemyStats { hp = 30, speed = 1.75f, damage = 10, xp = 3, radius = 0.38f, sprite = "Enemies/skeleton" };
                default: return new EnemyStats { hp = 950, speed = 1.35f, damage = 12, xp = 0, radius = 1.15f, sprite = "Enemies/slime_king" };
            }
        }

        // --- Senjata ---
        public static float WeaponBaseDamage(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Sword: return 12f;
                case WeaponId.Arrow: return 8f;
                case WeaponId.Lightning: return 15f;
                default: return 3f; // Thorns per tick
            }
        }

        public static float WeaponCooldown(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Sword: return 1.0f;
                case WeaponId.Arrow: return 0.6f;
                case WeaponId.Lightning: return 2.0f;
                default: return 0.5f;
            }
        }

        /// <summary>Damage +25% dari nilai dasar per level (lv5 = x2.0), sesuai GDD 7.2.</summary>
        public static float LevelDamage(WeaponId w, int lv) => WeaponBaseDamage(w) * (1f + 0.25f * (lv - 1));

        public static string WeaponName(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Sword: return "Pedang";
                case WeaponId.Arrow: return "Panah";
                case WeaponId.Lightning: return "Petir";
                default: return "Aura Duri";
            }
        }

        public static string WeaponIcon(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Sword: return "Icons/sword";
                case WeaponId.Arrow: return "Icons/arrow";
                case WeaponId.Lightning: return "Icons/lightning";
                default: return "Icons/thorns";
            }
        }

        public static string WeaponDesc(WeaponId w, int nextLv)
        {
            if (nextLv == 1)
            {
                switch (w)
                {
                    case WeaponId.Sword: return "Tebasan busur ke arah gerak.";
                    case WeaponId.Arrow: return "Menembak musuh terdekat, menembus 1 musuh.";
                    case WeaponId.Lightning: return "Menyambar 3 musuh acak di layar.";
                    default: return "Duri melukai musuh di sekitarmu terus-menerus.";
                }
            }
            switch (w)
            {
                case WeaponId.Sword: return nextLv == 5 ? "Damage +25%, tebas ke depan DAN belakang." : "Damage +25%, jangkauan +10%.";
                case WeaponId.Arrow: return nextLv == 3 || nextLv == 5 ? "Damage +25%, +1 anak panah." : "Damage +25%, tembus +1 musuh.";
                case WeaponId.Lightning: return "Damage +25%, +1 sambaran.";
                default: return "Damage +25%, radius +0,25.";
            }
        }

        // --- Pasif ---
        public static string PassiveName(PassiveId p)
        {
            switch (p)
            {
                case PassiveId.Might: return "Might";
                case PassiveId.Haste: return "Haste";
                case PassiveId.Heart: return "Heart";
                case PassiveId.Swift: return "Swift";
                default: return "Magnet";
            }
        }

        public static string PassiveIcon(PassiveId p)
        {
            switch (p)
            {
                case PassiveId.Might: return "Icons/might";
                case PassiveId.Haste: return "Icons/haste";
                case PassiveId.Heart: return "Icons/heart";
                case PassiveId.Swift: return "Icons/swift";
                default: return "Icons/magnet";
            }
        }

        public static string PassiveDesc(PassiveId p)
        {
            switch (p)
            {
                case PassiveId.Might: return "Damage semua senjata +10%.";
                case PassiveId.Haste: return "Cooldown semua senjata -6%.";
                case PassiveId.Heart: return "HP maksimum +20 (dan pulihkan 20).";
                case PassiveId.Swift: return "Kecepatan gerak +8%.";
                default: return "Radius ambil XP +30%.";
            }
        }

        public static string BlessingName(Blessing b)
        {
            switch (b)
            {
                case Blessing.Heart: return "Berkah Akar Tua (+30 HP)";
                case Blessing.Might: return "Berkah Bara Api (+15% damage)";
                case Blessing.Magnet: return "Berkah Kristal Bulan (+50% radius XP)";
                default: return "Tanpa berkah";
            }
        }
    }
}
