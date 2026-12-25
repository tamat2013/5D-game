using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>The cover of a kept world. It is the first line of its file, so a long list of worlds opens at once.</summary>
    [Serializable] public class Card { public string Id = "", Name = ""; public int Mode, Stars, Worlds = 1, Lines, Got, All, Biome, Folk; public bool Done; public long Made, Last; public float Played; public Plan Plan = new Plan(); }

    /// <summary>The shelf with all the worlds that were made. Every world has a file of its own: its cover, and then everything that happened in it.</summary>
    public class Shelf
    {
        readonly string dir; string Of(string id) => Path.Combine(dir, id + ".json");
        public Shelf(string dir)
        {
            this.dir = dir; Directory.CreateDirectory(dir);
            foreach (string f in Directory.GetFiles(dir, "*.new"))      // the game was stopped in the middle of a save: if the new file is whole, it is the right one
                try { if (Read(f) != null) File.Copy(f, f.Substring(0, f.Length - 4), true); File.Delete(f); }
                catch (Exception x) { Debug.LogWarning($"Could not repair {f}: {x.Message}"); }
        }

        /// <summary>The covers of all the worlds of one mode (or of both), the last one that was played first.</summary>
        public List<Card> All(int mode = -1)
        {
            var all = new List<Card>();
            foreach (string f in Directory.GetFiles(dir, "*.json"))
                try { using var r = new StreamReader(f); var c = JsonUtility.FromJson<Card>(r.ReadLine()); c.Id = Path.GetFileNameWithoutExtension(f); if (mode < 0 || c.Mode == mode) all.Add(c); }
                catch (Exception x) { Debug.LogWarning($"Could not read {f}: {x.Message}"); }
            return all.OrderByDescending(c => c.Last).ToList();
        }
        /// <summary>Everything about one world, or null if its file is broken.</summary>
        public SaveData Load(string id) { var d = Read(Of(id)); if (d != null) d.Id = id; return d; }
        static SaveData Read(string f)
        {
            try { using var r = new StreamReader(f); r.ReadLine(); return Whole(r.ReadToEnd()); }
            catch (Exception x) { Debug.LogWarning($"Could not read {f}: {x.Message}"); return null; }
        }
        static SaveData Whole(string text)
        {
            var d = JsonUtility.FromJson<SaveData>(text); return d != null && d.Version == 3 && d.Verses?.Count > 0 && (d.Mode == 1 || d.Lands?.Count > 0) ? d : throw new InvalidDataException("not a whole world");
        }
        /// <summary>Writes a new file first, and only then over the old one, so one of the two is always whole.</summary>
        public bool Save(Simulation sim)
        {
            var d = sim.Save(); long now = DateTime.UtcNow.Ticks; if (d.Id == "") { d.Made = now; while (File.Exists(Of(now.ToString("x")))) now++; d.Id = now.ToString("x"); }
            var c = new Card { Id = d.Id, Name = d.Name, Mode = d.Mode, Stars = d.Stars, Worlds = sim.Verses.Count(u => !u.Cut), Lines = d.Notes.Count, Got = d.Lit.Count, All = d.Mode == 1 ? sim.Level.Shards.Length : 0, Done = d.Done, Made = d.Made, Last = now, Played = d.Played, Plan = d.Plan };
            if (d.Lands.Count > 0) { c.Biome = d.Lands[0].Dna.Biome; c.Folk = d.Lands[0].Dna.Folk; }
            string f = Of(d.Id);
            try { File.WriteAllText(f + ".new", JsonUtility.ToJson(c) + "\n" + JsonUtility.ToJson(d)); File.Copy(f + ".new", f, true); File.Delete(f + ".new"); return true; }
            catch (Exception x) { Debug.LogWarning($"Could not save {f}: {x.Message}"); return false; }
        }
        public void Delete(string id) { try { File.Delete(Of(id)); } catch (Exception x) { Debug.LogWarning($"Could not delete {Of(id)}: {x.Message}"); } }
        /// <summary>The one save file of the older version of the game becomes the first world on the shelf. The old file gets another name, and stays.</summary>
        public void Adopt(string old)
        {
            if (!File.Exists(old)) return;
            try
            {
                var d = Whole(File.ReadAllText(old)); d.Name = "העולם הראשון"; if (!Save(new Simulation(d))) return;
                string to = old + ".bak"; for (int i = 2; File.Exists(to); i++) to = old + ".bak" + i; File.Move(old, to);
            }
            catch (Exception x) { Debug.LogWarning($"Could not read {old}: {x.Message}"); }
        }
    }
}
