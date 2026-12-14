using System;
using System.Collections.Generic;
using ITWerkstatt.Kern;

namespace ITWerkstatt.Skills
{
    public enum SkillStatus { Lernbar, ZuWenigXp, Gesperrt, Ausgeschlossen, Bald, Maximal }

    /// <summary>Haelt die gelernten Stufen und summiert die Wirkungen je Effekt.</summary>
    public class SkillSystem
    {
        readonly SkillBaum baum;
        readonly Dictionary<string, int> stufen = new();
        readonly float[] summe = new float[Enum.GetValues(typeof(SkillEffekt)).Length];
        readonly Dictionary<string, KeyValuePair<SkillEffekt, float>> extern_ = new();

        public event Action Geaendert;
        public SkillBaum Baum => baum;

        public SkillSystem(SkillBaum baum) => this.baum = baum;

        public int Stufe(string id) => id != null && stufen.TryGetValue(id, out var s) ? s : 0;
        public float Wert(SkillEffekt e) => summe[(int)e];
        public bool Aktiv(SkillEffekt e) => summe[(int)e] > 0f;

        public SkillStatus Status(SkillDaten s, long xp)
        {
            int st = Stufe(s.id);
            if (st >= s.stufen) return SkillStatus.Maximal;
            if (!s.Verfuegbar) return SkillStatus.Bald;
            if (!string.IsNullOrEmpty(s.ausschluss) && Stufe(s.ausschluss) > 0) return SkillStatus.Ausgeschlossen;
            if (!string.IsNullOrEmpty(s.voraussetzung) && Stufe(s.voraussetzung) < s.voraussetzungStufe) return SkillStatus.Gesperrt;
            return xp >= s.Kosten(st) ? SkillStatus.Lernbar : SkillStatus.ZuWenigXp;
        }

        public bool Lernen(SkillDaten s, Konto xp)
        {
            if (Status(s, xp.Betrag) != SkillStatus.Lernbar) return false;
            if (!xp.Ausgeben(s.Kosten(Stufe(s.id)))) return false;
            stufen[s.id] = Stufe(s.id) + 1;
            Neuberechnen();
            return true;
        }

        public bool IrgendwasLernbar(long xp)
        {
            foreach (var s in baum.skills) if (Status(s, xp) == SkillStatus.Lernbar) return true;
            return false;
        }

        public void Setzen(string id, int stufe)
        {
            // Auch unbekannte IDs behalten, damit ein kaputter Baum keinen Spielstand loescht
            stufen[id] = stufe;
        }

        public IEnumerable<KeyValuePair<string, int>> Alle() => stufen;

        /// <summary>Boni von ausserhalb des Baums, z. B. gekaufte Deko.</summary>
        public void SetzeExtern(string quelle, SkillEffekt e, float wert)
        {
            if (wert == 0f) extern_.Remove(quelle);
            else extern_[quelle] = new KeyValuePair<SkillEffekt, float>(e, wert);
            Neuberechnen();
        }

        public void Neuberechnen()
        {
            Array.Clear(summe, 0, summe.Length);
            foreach (var s in baum.skills)
            {
                int st = Stufe(s.id);
                if (st > 0) summe[(int)s.effekt] += s.wertProStufe * st;
            }
            foreach (var kv in extern_.Values) summe[(int)kv.Key] += kv.Value;
            Geaendert?.Invoke();
        }
    }
}
