using System.Collections.Generic;
using UnityEngine;

namespace Game5D
{
    public enum Role { Hurts, Heart, Calm }
    public enum Shape { Rock, Head, Fist, Orb, Shield, Heart }
    public struct Part { public Vector3 P; public float R, Yaw; public Role Role; public Shape Shape; }

    /// <summary>A boss is a pure function of world time: it moves only when the hero does, and it can be rewound.</summary>
    public class BossDef
    {
        public int Kind, Hits; public Vector3 P; public float Speed = 1, Seed; public string Name, Skin;
        public string Hint => Kind == 0 ? "האגרוף נח רגע על הקרקע, והלב עליו. קופצים אליו כשהזמן זז" : Kind == 1 ? "המגן נפתח פעם ביום ופעם בלילה. קופצים מעל הזרועות" : "הלב בקצה הזנב. חותכים את הדרך, או הולכים אחורה והוא יבוא";

        public void Parts(float t, int hit, List<Part> into)
        {
            into.Clear(); if (hit >= Hits) return;
            float speed = Speed * (1 + 0.12f * hit);
            void Add(Vector3 p, float r, Role role, Shape shape, float yaw = 0) => into.Add(new Part { P = P + p, R = r, Role = role, Shape = shape, Yaw = yaw });
            if (Kind == 0)
            {
                Add(new Vector3(0, 2, 0), 2.3f, Role.Hurts, Shape.Rock); Add(new Vector3(0, 5, 0), 2.7f, Role.Calm, Shape.Rock); Vector3 look = Vector3.zero;
                for (int k = 0; k < 2; k++)
                {
                    float c = t * speed / 9 + k * 0.5f, n = Mathf.Floor(c), u = c - n;
                    Vector3 Aim(float i) { float a = Seed + i * 2.4f + k * 3.1f; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7.5f; }
                    var at = Vector3.Lerp(Aim(n - 1), Aim(n), Ease(u / 0.2f)); at.y = u < 0.3f ? Mathf.Lerp(1.1f, 8, Ease(u / 0.12f)) : u < 0.36f ? Mathf.Lerp(8, 1.1f, Mathf.Pow((u - 0.3f) / 0.06f, 2)) : 1.1f;
                    bool falls = u >= 0.3f && u < 0.38f, heart = hit % 2 == k; Add(at, 1.7f, falls ? Role.Hurts : Role.Calm, Shape.Fist, -Mathf.Atan2(at.z, at.x) * Mathf.Rad2Deg);
                    if (heart) { Add(at + Vector3.up * 1.6f, 0.6f, u >= 0.38f ? Role.Heart : Role.Calm, Shape.Heart); look = at; }
                    var shoulder = new Vector3(at.x, 0, at.z).normalized * 2.6f + Vector3.up * 6; for (int i = 1; i <= 4; i++) Add(Vector3.Lerp(shoulder, at, i / 5f) + Vector3.up * Mathf.Sin(i * 0.63f), 0.75f, Role.Calm, Shape.Rock);
                }
                Add(new Vector3(0, 8.6f, 0), 1.7f, Role.Calm, Shape.Head, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            }
            else if (Kind == 1)
            {
                int arms = 2 + hit / 2; float spin = t * speed * 0.45f * (hit % 2 == 0 ? 1 : -1);
                for (int i = 0; i < arms; i++) for (int k = 0; k < 4; k++) { float a = Seed + spin + i * 2 * Mathf.PI / arms, r = 4.2f + k * 2.5f; Add(new Vector3(r * Mathf.Cos(a), 0.6f, r * Mathf.Sin(a)), 0.6f, Role.Hurts, Shape.Orb); }
                bool open = Levels.Night(t) > 0.5f == (hit % 2 == 0);
                Add(new Vector3(0, 1.4f, 0), 0.7f, open ? Role.Heart : Role.Calm, Shape.Heart); if (!open) Add(new Vector3(0, 1.4f, 0), 2.4f, Role.Hurts, Shape.Shield);
                Add(new Vector3(0, 5.5f + 0.3f * Mathf.Sin(t), 0), 1.5f, Role.Calm, Shape.Head, spin * Mathf.Rad2Deg); for (int i = 0; i < 6; i++) { float a = i * 1.047f - spin; Add(new Vector3(2.6f * Mathf.Cos(a), 5.2f, 2.6f * Mathf.Sin(a)), 0.45f, Role.Calm, Shape.Rock); }
            }
            else
            {
                int n = Mathf.Max(6, 14 - 2 * hit); float s = Seed + t * speed * 0.3f;
                Vector3 On(float q) => new Vector3(12 * Mathf.Sin(q), 0.95f + 0.25f * Mathf.Sin(q * 7), 8.4f * Mathf.Sin(2 * q));
                for (int i = 0; i < n; i++)
                {
                    float q = s - i * 0.14f; var d = On(q + 0.02f) - On(q); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    if (i == n - 1) Add(On(q), 0.6f, Role.Heart, Shape.Heart); else Add(On(q), i == 0 ? 1.25f : 0.95f - i * 0.025f, Role.Hurts, i == 0 ? Shape.Head : Shape.Orb, yaw);
                }
            }
        }
        static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
    }
}
