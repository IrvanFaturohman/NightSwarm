using System.Collections.Generic;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Pemutar SFX sederhana dengan pool AudioSource, variasi pitch, dan batas
    /// pemutaran per detik supaya 100 musuh yang terkena sekaligus tidak memekakkan telinga.
    /// Klip diambil dari Resources/Audio/SFX. Nama tanpa nomor (mis. "NS_SFX_Hit") akan
    /// memilih acak varian _01/_02/_03.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;

        readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        AudioSource music, ambience, voice;
        int next;
        float pickupChain; float lastPickup;
        float musicBase = 0.45f;

        public float sfxVolume = 0.8f;

        void Awake()
        {
            I = this;
            for (int i = 0; i < 16; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool.Add(s);
            }
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.playOnAwake = false; music.volume = 0.45f;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.loop = true; ambience.playOnAwake = false; ambience.volume = 0.5f;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false; voice.volume = 1f;
        }

        AudioClip[] Clips(string folder, string name)
        {
            string key = folder + "/" + name;
            if (cache.TryGetValue(key, out var c)) return c;
            var list = new List<AudioClip>();
            var single = Resources.Load<AudioClip>("Audio/" + key);
            if (single) list.Add(single);
            for (int i = 1; i <= 4; i++)
            {
                var v = Resources.Load<AudioClip>($"Audio/{key}_{i:00}");
                if (v) list.Add(v);
            }
            c = list.ToArray();
            cache[key] = c;
            return c;
        }

        /// <param name="minInterval">jeda minimum antar pemutaran klip yang sama (detik, waktu nyata)</param>
        public void Play(string name, float volume = 1f, float pitchJitter = 0.08f, float minInterval = 0.05f, float pitch = 1f)
        {
            var clips = Clips("SFX", name);
            if (clips.Length == 0) return;
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(name, out var t) && now - t < minInterval) return;
            lastPlay[name] = now;
            var src = pool[next];
            next = (next + 1) % pool.Count;
            src.clip = clips[Random.Range(0, clips.Length)];
            src.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            src.volume = volume * sfxVolume;
            src.Play();
        }

        /// <summary>Nada ambil XP naik bertahap jika diambil beruntun (GDD bagian 11).</summary>
        public void PlayPickup()
        {
            float now = Time.unscaledTime;
            pickupChain = now - lastPickup < 0.35f ? Mathf.Min(pickupChain + 1f, 12f) : 0f;
            lastPickup = now;
            Play("NS_SFX_Pickup", 0.45f, 0f, 0.03f, 1f + pickupChain * 0.06f);
        }

        public void PlayMusic(string name, float volume = 0.45f, bool loop = true)
        {
            var clips = Clips("Music", name);
            if (clips.Length == 0) { music.Stop(); return; }
            musicBase = volume;
            if (music.clip == clips[0] && music.isPlaying) return;
            music.clip = clips[0];
            music.loop = loop;
            music.volume = volume;
            music.Play();
        }

        void Update()
        {
            // ducking: musik mengecil saat NPC berbicara supaya dialog jelas
            float target = musicBase * (voice.isPlaying ? 0.4f : 1f);
            music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * 1.5f);
        }

        public void StopMusic() => music.Stop();

        public void PlayAmbience(string name, float volume = 0.5f)
        {
            var clips = Clips("Music", name);
            if (clips.Length == 0) return;
            if (ambience.clip == clips[0] && ambience.isPlaying) return;
            ambience.clip = clips[0];
            ambience.volume = volume;
            ambience.Play();
        }

        /// <summary>Memutar voice line (ElevenLabs) untuk node dialog jika file-nya ada.</summary>
        public bool PlayVoice(string id)
        {
            voice.Stop();
            if (string.IsNullOrEmpty(id)) return false;
            var clip = Resources.Load<AudioClip>("Audio/Voice/" + id);
            if (!clip) return false;
            voice.clip = clip;
            voice.Play();
            return true;
        }

        public void StopVoice() => voice.Stop();
        public bool VoicePlaying => voice.isPlaying;

    }
}
