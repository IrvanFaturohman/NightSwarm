using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    public struct UpgradeOption
    {
        public bool isWeapon, isPotion;
        public WeaponId weapon;
        public PassiveId passive;
        public int nextLevel;

        public string Title => isPotion ? "Ramuan Nenek" : isWeapon ? GameData.WeaponName(weapon) : GameData.PassiveName(passive);
        public string Icon => isPotion ? "Icons/heart" : isWeapon ? GameData.WeaponIcon(weapon) : GameData.PassiveIcon(passive);
        public string Desc => isPotion ? "Pulihkan 30 HP." : isWeapon ? GameData.WeaponDesc(weapon, nextLevel) : GameData.PassiveDesc(passive);
        public string LevelText => isPotion ? "" : nextLevel == 1 ? "BARU!" : "Lv " + nextLevel;
    }

    /// <summary>XP, naik level, dan pilihan 1 dari 3 kartu upgrade (GDD 5.1 & 7.4).</summary>
    public class LevelSystem : MonoBehaviour
    {
        int pending;
        bool choosing;
        UpgradeOption[] current;

        public bool Choosing => choosing;
        public int XpNeeded => GameData.XpToNext(RunState.Current.level);

        public void ResetAll() { pending = 0; choosing = false; }

        public void AddXp(int amount)
        {
            var rs = RunState.Current;
            rs.xp += amount;
            while (rs.xp >= GameData.XpToNext(rs.level))
            {
                rs.xp -= GameData.XpToNext(rs.level);
                rs.level++;
                pending++;
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Night || gm.Ending || gm.Player == null || gm.Player.Dead) return;
            if (!choosing && pending > 0 && !gm.UI.DialogOpen && !gm.PausedByMenu) Open();
        }

        void Open()
        {
            pending--;
            choosing = true;
            current = Roll();
            GameManager.I.SetPaused(true);
            AudioManager.I.Play("NS_SFX_LevelUp", 0.8f, 0f, 0.1f);
            GameManager.I.UI.ShowLevelUp(current, RunState.Current.level);
        }

        public void Choose(int index)
        {
            if (!choosing || current == null || index < 0 || index >= current.Length) return;
            var o = current[index];
            var rs = RunState.Current;
            if (o.isPotion) GameManager.I.Player.RefreshMaxHp(30f);
            else if (o.isWeapon) rs.weapons[o.weapon] = o.nextLevel;
            else
            {
                rs.passives[o.passive] = o.nextLevel;
                if (o.passive == PassiveId.Heart) GameManager.I.Player.RefreshMaxHp(20f);
            }
            rs.pickedLog.Add($"{FormatTime(rs.time)} Lv{rs.level - pending}: {o.Title} {o.LevelText}");
            choosing = false;
            GameManager.I.UI.HideLevelUp();
            AudioManager.I.Play("NS_SFX_UIClick", 0.7f, 0f, 0.05f);
            GameManager.I.SetPaused(false);
        }

        public static string FormatTime(float t) => $"{(int)(t / 60):00}:{(int)(t % 60):00}";

        UpgradeOption[] Roll()
        {
            var rs = RunState.Current;
            var options = new List<UpgradeOption>();
            int weaponCount = rs.weapons.Count;
            foreach (WeaponId w in System.Enum.GetValues(typeof(WeaponId)))
            {
                int lv = rs.Weapon(w);
                if (lv >= GameData.MaxItemLevel) continue;
                if (lv == 0 && weaponCount >= GameData.MaxWeapons) continue;
                options.Add(new UpgradeOption { isWeapon = true, weapon = w, nextLevel = lv + 1 });
                if (lv == 0) options.Add(new UpgradeOption { isWeapon = true, weapon = w, nextLevel = 1 }); // senjata baru lebih sering muncul
            }
            foreach (PassiveId p in System.Enum.GetValues(typeof(PassiveId)))
            {
                int lv = rs.Passive(p);
                if (lv >= GameData.MaxItemLevel) continue;
                options.Add(new UpgradeOption { passive = p, nextLevel = lv + 1 });
            }

            var result = new List<UpgradeOption>();
            while (result.Count < 3 && options.Count > 0)
            {
                var pick = options[Random.Range(0, options.Count)];
                result.Add(pick);
                options.RemoveAll(o => o.isWeapon == pick.isWeapon && (pick.isWeapon ? o.weapon == pick.weapon : o.passive == pick.passive));
            }
            if (result.Count == 0) result.Add(new UpgradeOption { isPotion = true });
            return result.ToArray();
        }
    }
}
