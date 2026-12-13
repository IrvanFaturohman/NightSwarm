using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace NightSwarm
{
    /// <summary>
    /// Brann: bergerak 8 arah (WASD/panah/stik kiri) + dash (Spasi/tombol A).
    /// Tidak ada tombol serang: WeaponSystem menembak otomatis.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly int RimId = Shader.PropertyToID("_RimColor");

        public Vector2 Pos;
        public Vector2 MoveDir;                 // arah input saat ini (0 jika diam)
        public Vector2 Facing = Vector2.right;  // arah hadap terakhir
        public float radius = 0.35f;
        public float hp, maxHp;
        public bool Dead;
        public bool InputEnabled = true;

        // diisi DemoAutopilot saat merekam video
        public bool autopilot;
        public Vector2 autoMove;
        public bool autoDash;

        public float DashReady01 => 1f - Mathf.Clamp01(dashCd / GameData.DashCooldown);

        SpriteRenderer sr, hpBack, hpFill;
        Transform visual;
        MaterialPropertyBlock mpb;
        Light2D torch;
        float dashCd, dashTime, invuln, hurtFlash, animT;
        Vector2 dashDir;
        bool nightMode;

        public static PlayerController Create(Transform parent, Vector2 pos, bool night)
        {
            var go = new GameObject("Player_Brann");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<PlayerController>();
            var shadow = Art.NewSprite("Shadow", Art.Glow, go.transform, 1, -31000);
            shadow.color = new Color(0, 0, 0, 0.5f);
            shadow.transform.localScale = new Vector3(0.95f, 0.38f, 1f);
            shadow.transform.localPosition = new Vector3(0, -0.6f, 0);
            p.sr = Art.NewSprite("Visual", Art.Get("Characters/brann"), go.transform, 2);
            p.visual = p.sr.transform;
            p.mpb = new MaterialPropertyBlock();
            p.sr.GetPropertyBlock(p.mpb);
            p.mpb.SetColor(RimId, new Color(1f, 0.93f, 0.75f, 1f)); // outline terang (GDD 11: pemain selalu terlihat)
            p.sr.SetPropertyBlock(p.mpb);

            // obor: cahaya hangat yang mengikuti pemain
            var lightGo = new GameObject("Torch");
            lightGo.transform.SetParent(go.transform, false);
            p.torch = lightGo.AddComponent<Light2D>();
            p.torch.lightType = Light2D.LightType.Point;
            p.torch.color = new Color(1f, 0.82f, 0.6f);
            p.torch.intensity = 0.9f;
            p.torch.pointLightInnerRadius = 1.5f;
            p.torch.pointLightOuterRadius = 5.5f;
            p.torch.falloffIntensity = 0.6f;

            if (night)
            {
                p.hpBack = Art.NewSprite("HpBack", Art.Pixel, go.transform, 1, 24000);
                p.hpBack.color = new Color(0.1f, 0.05f, 0.12f, 0.9f);
                p.hpBack.transform.localPosition = new Vector3(0, -0.85f, 0);
                p.hpBack.transform.localScale = new Vector3(0.9f, 0.1f, 1f);
                p.hpFill = Art.NewSprite("HpFill", Art.Pixel, go.transform, 1, 24001);
                p.hpFill.color = new Color(0.91f, 0.31f, 0.22f);
            }
            p.nightMode = night;
            p.Pos = pos;
            go.transform.position = pos;
            p.maxHp = p.hp = RunState.Current.MaxHp;
            return p;
        }

        public void RefreshMaxHp(float heal)
        {
            maxHp = RunState.Current.MaxHp;
            hp = Mathf.Min(maxHp, hp + heal);
        }

        Vector2 ReadMove()
        {
            if (autopilot) return autoMove;
            Vector2 v = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
            }
            var g = Gamepad.current;
            if (g != null && g.leftStick.ReadValue().sqrMagnitude > 0.04f) v = g.leftStick.ReadValue();
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        bool ReadDash()
        {
            if (autopilot) { bool d = autoDash; autoDash = false; return d; }
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Paused || Dead) return;
            float dt = Time.deltaTime;
            animT += dt;

            MoveDir = InputEnabled ? ReadMove() : Vector2.zero;
            if (MoveDir.sqrMagnitude > 0.01f) Facing = MoveDir.normalized;

            dashCd -= dt; invuln -= dt;
            if (nightMode && InputEnabled && dashCd <= 0f && ReadDash())
            {
                dashCd = GameData.DashCooldown * (RunState.Current.blessing == Blessing.None ? 1f : 1f);
                dashTime = GameData.DashDuration;
                invuln = GameData.DashInvuln;
                dashDir = Facing;
                AudioManager.I.Play("NS_SFX_Dash", 0.7f);
                Particles.Burst(Pos, new Color(0.8f, 0.8f, 1f, 0.8f), 5, 2f);
            }

            Vector2 vel;
            if (dashTime > 0f)
            {
                dashTime -= dt;
                vel = dashDir * (GameData.DashDistance / GameData.DashDuration);
            }
            else vel = MoveDir * GameData.PlayerSpeed * RunState.Current.SpeedMult;

            Pos += vel * dt;
            if (!nightMode)
            {
                Pos = Vector2.ClampMagnitude(Pos, 7.5f);                      // kemah: tetap di area api unggun
                if (Pos.magnitude < 0.9f) Pos = Pos.sqrMagnitude > 0.0001f ? Pos.normalized * 0.9f : new Vector2(-0.9f, 0f); // jangan masuk api
            }
            transform.position = new Vector3(Pos.x, Pos.y, 0);

            // animasi prosedural: memantul saat berjalan, condong saat dash
            bool moving = MoveDir.sqrMagnitude > 0.01f;
            if (Mathf.Abs(Facing.x) > 0.1f) sr.flipX = Facing.x < 0f;
            float bob = moving ? Mathf.Abs(Mathf.Sin(animT * 11f)) * 0.1f : Mathf.Sin(animT * 2.5f) * 0.02f;
            visual.localPosition = new Vector3(0, bob, 0);
            visual.localRotation = Quaternion.Euler(0, 0, dashTime > 0f ? (sr.flipX ? 18f : -18f) : (moving ? Mathf.Sin(animT * 11f) * 4f : 0f));
            visual.localScale = dashTime > 0f ? new Vector3(1.15f, 0.88f, 1f) : Vector3.one;
            sr.sortingOrder = -(int)(Pos.y * 20f);
            sr.color = invuln > 0f ? new Color(1, 1, 1, 0.6f) : Color.white;

            if (hurtFlash > 0f)
            {
                hurtFlash = Mathf.Max(0f, hurtFlash - dt * 6f);
                sr.GetPropertyBlock(mpb);
                mpb.SetFloat(FlashId, hurtFlash);
                mpb.SetColor(FlashColorId, new Color(1f, 0.25f, 0.2f));
                sr.SetPropertyBlock(mpb);
            }

            if (hpFill)
            {
                float f = Mathf.Clamp01(hp / maxHp);
                hpFill.transform.localScale = new Vector3(0.86f * f, 0.06f, 1f);
                hpFill.transform.localPosition = new Vector3(-0.43f * (1f - f), -0.85f, 0);
            }

            if (torch) torch.intensity = 0.85f + Mathf.Sin(animT * 9f) * 0.04f + Mathf.Sin(animT * 23f) * 0.03f;
        }

        public void TakeDamage(float dmg)
        {
            if (Dead || invuln > 0f || GameManager.I.State != GameState.Night || GameManager.I.Ending) return;
            hp -= dmg;
            hurtFlash = 1f;
            GameManager.I.Cam.Shake(0.12f, 0.12f);
            AudioManager.I.Play("NS_SFX_Parry", 0.35f, 0.1f, 0.15f, 0.8f);
            if (hp <= 0f)
            {
                hp = 0f;
                Dead = true;
                Particles.Burst(Pos, new Color(0.9f, 0.3f, 0.25f), 20, 4f);
                GameManager.I.OnPlayerDied();
            }
        }

        public void SetTorch(float intensityMul, float radius)
        {
            if (!torch) return;
            torch.pointLightOuterRadius = radius;
        }
    }
}
