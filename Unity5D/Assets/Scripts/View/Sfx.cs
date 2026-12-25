using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game5D.View
{
    /// <summary>All sounds are made in code. The tune plays at the speed of time: it stops when time stops, and runs backwards when time does.</summary>
    public class Sfx
    {
        const int Hz = 44100;
        readonly AudioSource one, music;
        readonly Dictionary<GameEvent, AudioClip> clips = new Dictionary<GameEvent, AudioClip>();

        public Sfx(GameObject host)
        {
            one = host.AddComponent<AudioSource>(); music = host.AddComponent<AudioSource>();
            float Tau(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
            int[] tune = { 0, 4, 7, 9, 12, 9, 7, 4, 5, 9, 12, 14, 12, 9, 7, 5, 0, 4, 7, 12, 16, 12, 9, 7, 5, 7, 9, 5, 7, 4, 2, 7 }, bass = { 0, 5, 0, 7 };
            const float Beat = 0.21f;
            float Note(int n, float t) => 262 * Mathf.Pow(2, n / 12f) * t;
            music.clip = Make("tune", tune.Length * Beat, t =>
            {
                int i = Mathf.Min(tune.Length - 1, (int)(t / Beat)); float k = t - i * Beat, b = t % (Beat * 4);
                float pluck = Mathf.Min(1, k * 200) * Mathf.Exp(-9 * k) * Mathf.Min(1, (Beat - k) * 100), hum = Mathf.Min(1, b * 100) * Mathf.Exp(-3.5f * b);
                return (Tau(Note(tune[i], 1), t) + 0.35f * Tau(Note(tune[i] + 12, 1), t)) * pluck * 0.3f + Tau(Note(bass[i / 8] - 24, 1), t) * hum * 0.35f;
            }, false);
            music.loop = true; music.volume = 0; music.Play();
            clips[GameEvent.Jump] = Make("jump", 0.16f, t => Tau(260 + 900 * t, t) * 0.25f);
            clips[GameEvent.Shard] = Make("shard", 0.7f, t => (Tau(880, t) + Tau(1320, t) * (t > 0.09f ? 1 : 0) + Tau(1760, t) * (t > 0.18f ? 1 : 0)) * 0.18f);
            clips[GameEvent.Fork] = Make("fork", 0.8f, t => (Tau(220 + 200 * t, t) + Tau(220 - 90 * t, t) + Tau(220, t)) * 0.2f);
            clips[GameEvent.Shift] = Make("shift", 0.4f, t => Tau(300 + 260 * Mathf.Sin(t * 14), t) * 0.3f);
            clips[GameEvent.Reach] = Make("reach", 0.3f, t => Tau(420 - 500 * t, t) * 0.25f); clips[GameEvent.Press] = Make("press", 0.6f, t => (Tau(392, t) + Tau(523, t) * (t > 0.12f ? 1 : 0)) * 0.2f);
            clips[GameEvent.Phase] = Make("phase", 0.5f, t => (Tau(180 + 500 * t, t) + Tau(270 + 750 * t, t)) * 0.14f);
            var noise = new System.Random(3); float low = 0; clips[GameEvent.Splash] = Make("splash", 0.6f, t => { low += ((float)noise.NextDouble() * 2 - 1 - low) * 0.35f; return low * 0.5f; });
            clips[GameEvent.Hurt] = Make("hurt", 0.35f, t => { low += ((float)noise.NextDouble() * 2 - 1 - low) * 0.2f; return low * 0.6f + Tau(170 - 200 * t, t) * 0.3f; });
            clips[GameEvent.Hit] = Make("hit", 0.6f, t => (Tau(180 - 120 * t, t) + Tau(700 + 600 * t, t) * 0.6f) * 0.3f); clips[GameEvent.Flip] = Make("flip", 0.55f, t => (Tau(330, t) + Tau(495, t) * (t > 0.1f ? 1 : 0) + Tau(248, t) * (t > 0.2f ? 1 : 0)) * 0.13f);
            clips[GameEvent.BossDown] = Make("boss", 2.2f, t => { low += ((float)noise.NextDouble() * 2 - 1 - low) * 0.06f; return low * 1.4f + (Tau(262, t) + Tau(330, t) * (t > 0.3f ? 1 : 0) + Tau(392, t) * (t > 0.6f ? 1 : 0) + Tau(523, t) * (t > 0.9f ? 1 : 0)) * 0.14f; });
            clips[GameEvent.Doom] = Make("doom", 2.6f, t => { low += ((float)noise.NextDouble() * 2 - 1 - low) * 0.04f; return low * 2.2f + Tau(70 - 12 * t, t) * 0.35f; });
            clips[GameEvent.Power] = Make("power", 1.2f, t => (Tau(392, t) + Tau(587, t) * (t > 0.12f ? 1 : 0) + Tau(784, t) * (t > 0.24f ? 1 : 0) + Tau(1175, t) * (t > 0.36f ? 1 : 0)) * 0.15f);
            clips[GameEvent.Talk] = Make("talk", 0.22f, t => Tau(300 + 90 * Mathf.Sin(t * 60), t) * 0.16f); clips[GameEvent.Take] = Make("take", 0.25f, t => (Tau(520, t) + Tau(780, t) * (t > 0.07f ? 1 : 0)) * 0.16f); clips[GameEvent.Put] = Make("put", 0.2f, t => Tau(240 - 400 * t, t) * 0.3f);
            clips[GameEvent.Round] = Make("round", 3.2f, t => (Tau(98, t) + Tau(147, t) * Mathf.Clamp01(t * 1.5f) + Tau(196 + 50 * t, t) * Mathf.Clamp01(t - 0.7f) + Tau(392 + 100 * t, t) * Mathf.Clamp01(t - 1.4f) * 0.6f) * 0.17f);
            clips[GameEvent.Open] = Make("open", 0.9f, t => { low += ((float)noise.NextDouble() * 2 - 1 - low) * 0.12f; return low * 0.6f * Mathf.Clamp01(t * 4) + (Tau(147, t) + Tau(220, t) * Mathf.Clamp01(t * 5 - 0.5f) + Tau(294 + 30 * t, t) * Mathf.Clamp01(t * 5 - 1.5f)) * 0.14f; });
            clips[GameEvent.Door] = Make("door", 0.8f, t => { low += ((float)noise.NextDouble() * 2 - 1 - low) * 0.2f; return low * 0.5f * Mathf.Clamp01(t * 5) + (Tau(294 + 120 * t, t) + Tau(441 + 180 * t, t) * Mathf.Clamp01(t * 4)) * 0.13f; });
            clips[GameEvent.Cut] = Make("cut", 0.9f, t => { low += ((float)noise.NextDouble() * 2 - 1 - low) * 0.5f; return low * 0.35f * (noise.Next(9) < 4 ? 1 : 0.3f) + Tau(430 - 210 * t, t) * 0.17f; });
            clips[GameEvent.Win] = Make("win", 1.6f, t => (Tau(523, t) + Tau(659, t) * (t > 0.15f ? 1 : 0) + Tau(784, t) * (t > 0.3f ? 1 : 0) + Tau(1047, t) * (t > 0.45f ? 1 : 0)) * 0.16f);
        }

        static AudioClip Make(string name, float seconds, Func<float, float> wave, bool fade = true)
        {
            var d = new float[(int)(seconds * Hz)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Hz, k = t / seconds;
                d[i] = wave(t) * (fade ? Mathf.Min(1, t * 200) * (1 - k) * (1 - k) : 1);
            }
            var c = AudioClip.Create(name, d.Length, 1, Hz, false); c.SetData(d, 0); return c;
        }

        public void Play(GameEvent e) { if (clips.TryGetValue(e, out var clip)) one.PlayOneShot(clip, 0.7f); }
        public void Tick(bool playing, float rate)
        {
            music.volume = Mathf.MoveTowards(music.volume, playing ? 0.3f : 0.15f, Time.deltaTime);
            music.pitch = Mathf.Lerp(music.pitch, playing ? Mathf.Clamp(rate, -2, 2) : 0.8f, 1 - Mathf.Exp(-6 * Time.deltaTime));
        }
    }
}
