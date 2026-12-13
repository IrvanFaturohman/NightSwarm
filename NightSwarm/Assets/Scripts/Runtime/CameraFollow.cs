using UnityEngine;

namespace NightSwarm
{
    /// <summary>Kamera mengikuti pemain dengan sedikit smoothing + screen shake.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smooth = 10f;
        float shakeTime, shakeAmp;
        Vector3 basePos;

        public void Snap()
        {
            if (!target) return;
            basePos = new Vector3(target.position.x, target.position.y, -10f);
            transform.position = basePos;
        }

        public void Shake(float amp, float time)
        {
            shakeAmp = Mathf.Max(shakeAmp, amp);
            shakeTime = Mathf.Max(shakeTime, time);
        }

        void LateUpdate()
        {
            if (target)
            {
                Vector3 want = new Vector3(target.position.x, target.position.y, -10f);
                basePos = Vector3.Lerp(basePos, want, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
            }
            Vector3 off = Vector3.zero;
            if (shakeTime > 0f && !(GameManager.I && GameManager.I.Paused))
            {
                shakeTime -= Time.unscaledDeltaTime;
                off = (Vector3)(Random.insideUnitCircle * shakeAmp);
                if (shakeTime <= 0f) shakeAmp = 0f;
            }
            transform.position = basePos + off;
        }
    }
}
