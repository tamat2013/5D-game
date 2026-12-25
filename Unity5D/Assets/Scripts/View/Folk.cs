using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D.View
{
    /// <summary>What the people wear: everybody has their own clothes, hair and hat.</summary>
    public sealed partial class WorldView
    {
        static readonly string[] clothes = { "Cloth", "Scarf", "Lining", "Trousers", "Hide", "HideB", "Cap", "White" };

        /// <summary>The model of a person has a hat, long hair and a beard; everyone keeps only their own.</summary>
        static void Dress(Transform t, bool she, Dice dice)
        {
            bool hat = dice.Next() < (she ? 0.3f : 0.5f), beard = !she && dice.Next() < 0.45f;
            foreach (var c in t.GetComponentsInChildren<Transform>()) if (c.name == "Hat" && !hat || c.name == "Long" && !she || c.name == "Beard" && !beard) c.gameObject.SetActive(false);
        }

        /// <summary>Everyone wears their own colours.</summary>
        void Colour(Transform t, Dice dice)
        {
            var own = new Dictionary<Material, Material>();
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                string name = named.FirstOrDefault(x => x.Value == m).Key; bool hair = name == "Hair" || name == "Wood"; if (name == null || !hair && !clothes.Contains(name)) return m; if (own.TryGetValue(m, out var mine)) return mine;
                mine = Own(Look.Make(name)); Color.RGBToHSV(mine.GetColor("_BaseColor"), out _, out float s, out float v);
                mine.SetColor("_BaseColor", hair ? Color.HSVToRGB(dice.Range(0.02f, 0.11f), dice.Range(0.25f, 0.65f), v * dice.Range(0.35f, 1.7f), true) : Color.HSVToRGB(dice.Next(), Mathf.Clamp(s, 0.3f, 0.58f), v * (Look.Realistic ? 0.5f : 0.8f), true));
                return own[m] = mine;
            }).ToArray();
        }
    }
}
