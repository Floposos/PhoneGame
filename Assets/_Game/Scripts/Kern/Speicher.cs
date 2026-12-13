using System;
using System.Collections.Generic;
using System.IO;
using ITWerkstatt.Ausbau;
using ITWerkstatt.Items;
using ITWerkstatt.Lagerung;
using ITWerkstatt.Personal;
using UnityEngine;

namespace ITWerkstatt.Kern
{
    /// <summary>
    /// Speichert Geld, Erfahrung, Skills und die Inhalte aller Lager als JSON im App-Ordner.
    /// Automatisch alle paar Sekunden und sobald die App in den Hintergrund geht.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class Speicher : MonoBehaviour
    {
        const int Version = 3;
        [SerializeField] float intervall = 10f;

        [Serializable]
        class Stand
        {
            public int version;
            public long geld;
            public long xp;
            public List<string> skillIds = new();
            public List<int> skillStufen = new();
            public List<string> lagerIds = new();
            public List<string> lagerInhalte = new();
            public List<string> kaufIds = new();
            public List<long> kaufBezahlt = new();
            public List<bool> kaufGekauft = new();
            public string team = "";
            public long zeitpunkt;
        }

        public static string Pfad => Path.Combine(Application.persistentDataPath, "spielstand.json");

        /// <summary>Wann zuletzt gespeichert wurde (fuer spaeteren Offline-Verdienst).</summary>
        public DateTime? LetzterStand { get; private set; }

        float timer;
        bool geladen;

        void Start()
        {
            Laden();
            geladen = true;
        }

        void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < intervall) return;
            timer = 0f;
            Speichern();
        }

        void OnApplicationPause(bool pausiert)
        {
            if (pausiert) Speichern();
        }

        void OnApplicationQuit() => Speichern();

        public void Speichern()
        {
            if (!geladen || Spiel.I == null) return;
            var s = new Stand
            {
                version = Version,
                geld = Spiel.I.Konto.Betrag,
                xp = Spiel.I.Erfahrung.Betrag,
                zeitpunkt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            foreach (var kv in Spiel.I.Skills.Alle())
            {
                s.skillIds.Add(kv.Key);
                s.skillStufen.Add(kv.Value);
            }
            foreach (var k in Kaufbar.Alle)
            {
                s.kaufIds.Add(k.Id);
                s.kaufBezahlt.Add(k.Bezahlt);
                s.kaufGekauft.Add(k.Gekauft);
            }
            if (Team.I) s.team = Team.I.Speichern();
            var typen = new List<ItemTyp>();
            foreach (var l in FindObjectsByType<Lager>(FindObjectsSortMode.None))
            {
                if (string.IsNullOrEmpty(l.SpeicherId)) continue;
                typen.Clear();
                l.Inhalt(typen);
                s.lagerIds.Add(l.SpeicherId);
                s.lagerInhalte.Add(string.Join(",", typen.ConvertAll(t => ((int)t).ToString())));
            }
            try
            {
                // Erst in eine Zwischendatei, dann ersetzen: ein Absturz beim Schreiben zerstoert so keinen Stand
                string tmp = Pfad + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(s));
                if (File.Exists(Pfad)) File.Delete(Pfad);
                File.Move(tmp, Pfad);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Speichern fehlgeschlagen: {e.Message}");
            }
        }

        void Laden()
        {
            if (!File.Exists(Pfad))
            {
                Spiel.I.Konto.Setzen(Spiel.I.Werte.startgeld);
                return;
            }
            Stand s;
            try { s = JsonUtility.FromJson<Stand>(File.ReadAllText(Pfad)); }
            catch (Exception e) { Debug.LogWarning($"Spielstand unlesbar, starte neu: {e.Message}"); return; }
            if (s == null) return;

            Spiel.I.Konto.Setzen(s.geld);
            Spiel.I.Erfahrung.Setzen(s.xp);
            for (int i = 0; i < s.skillIds.Count && i < s.skillStufen.Count; i++)
                Spiel.I.Skills.Setzen(s.skillIds[i], s.skillStufen[i]);
            Spiel.I.Skills.Neuberechnen();

            // Erst Ausbauten anwenden, damit die Lager gekaufter Stationen aktiv sind
            foreach (var k in Kaufbar.Alle)
            {
                int i = s.kaufIds.IndexOf(k.Id);
                if (i >= 0) k.Setzen(i < s.kaufGekauft.Count && s.kaufGekauft[i], i < s.kaufBezahlt.Count ? s.kaufBezahlt[i] : 0);
                else if (s.version < 2 && k.InAltstandGekauft) k.Setzen(true, 0);
            }

            if (Team.I) Team.I.Laden(s.team);

            var lager = new Dictionary<string, Lager>();
            foreach (var l in FindObjectsByType<Lager>(FindObjectsSortMode.None))
                if (!string.IsNullOrEmpty(l.SpeicherId)) lager[l.SpeicherId] = l;
            for (int i = 0; i < s.lagerIds.Count && i < s.lagerInhalte.Count; i++)
            {
                if (!lager.TryGetValue(s.lagerIds[i], out var l) || string.IsNullOrEmpty(s.lagerInhalte[i])) continue;
                foreach (var teil in s.lagerInhalte[i].Split(','))
                {
                    if (!int.TryParse(teil, out int t)) continue;
                    l.SofortAufnehmen(Spiel.I.Katalog.Erzeuge((ItemTyp)t, l.Anker.position, l.Anker.rotation));
                }
            }
            if (s.zeitpunkt > 0) LetzterStand = DateTimeOffset.FromUnixTimeSeconds(s.zeitpunkt).UtcDateTime;
        }

        public static void Loeschen()
        {
            if (File.Exists(Pfad)) File.Delete(Pfad);
        }
    }
}
