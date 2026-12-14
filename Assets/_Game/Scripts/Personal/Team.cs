using System;
using System.Collections;
using System.Collections.Generic;
using ITWerkstatt.Ausbau;
using ITWerkstatt.Kern;
using ITWerkstatt.Skills;
using Unity.AI.Navigation;
using UnityEngine;

namespace ITWerkstatt.Personal
{
    /// <summary>
    /// Verwaltet die Helfer: Einstellen, Trainieren, Kurse, Spielstand.
    /// Das Personalbuero (Kaufbar) schaltet das Team frei, Team-Skills geben weitere Plaetze.
    /// </summary>
    public class Team : MonoBehaviour
    {
        public static Team I { get; private set; }

        [SerializeField] Helfer helferVorlage;
        [SerializeField] Kaufbar personalbuero;
        [SerializeField] Transform eingang;
        [SerializeField] Transform[] warteplaetze;
        [SerializeField] NavMeshSurface navMesh;

        [Header("Kosten")]
        [SerializeField] int einstellenBasis = 80;
        [SerializeField] float einstellenFaktor = 2f;
        [SerializeField] int trainingBasis = 40;
        [SerializeField] float trainingFaktor = 1.65f;
        [SerializeField] int maxStufe = 10;

        public static readonly string[] Namen =
        {
            "Kevin", "Mandy", "Dennis", "Chantal", "Torsten", "Sabine", "Bernd", "Jule", "Lukas", "Emre", "Mia", "Ole",
            "Finn", "Leonie", "Paul", "Nina", "Jonas", "Lara", "Ben", "Hanna", "Murat", "Svenja", "Timo", "Pia",
        };

        readonly List<HelferDaten> daten = new();
        readonly List<Helfer> helfer = new();
        bool navGeplant;

        public event Action Geaendert;
        public IReadOnlyList<HelferDaten> Daten => daten;
        public IReadOnlyList<Helfer> Alle => helfer;
        public bool Freigeschaltet => personalbuero && personalbuero.Gekauft;
        public int Plaetze => Mathf.RoundToInt(Spiel.Wert(SkillEffekt.HelferPlaetze));
        public bool PlatzFrei => Freigeschaltet && daten.Count < Plaetze;
        public int EinstellKosten => Mathf.RoundToInt(einstellenBasis * Mathf.Pow(einstellenFaktor, daten.Count));
        public int MaxStufe => maxStufe;
        public static bool SchulungsraumDa => Schulungsraum.Aktiv != null;

        void Awake()
        {
            I = this;
            Kaufbar.Veraendert += BeiKauf;
        }

        void OnDestroy()
        {
            Kaufbar.Veraendert -= BeiKauf;
            if (I == this) I = null;
        }

        void BeiKauf(Kaufbar k) => NavMeshPlanen();

        IEnumerator Start()
        {
            yield return null;
            NavMeshBauen();
        }

        // ---------- NavMesh ----------

        void NavMeshPlanen()
        {
            if (navGeplant || !isActiveAndEnabled) return;
            navGeplant = true;
            StartCoroutine(NavMeshSpaeter());
        }

        IEnumerator NavMeshSpaeter()
        {
            yield return null;
            navGeplant = false;
            NavMeshBauen();
        }

        void NavMeshBauen()
        {
            if (!navMesh) return;
            Physics.SyncTransforms();
            navMesh.BuildNavMesh();
            foreach (var h in helfer) if (h) h.NavMeshNeu();
        }

        // ---------- Werte ----------

        public float Geschick(HelferDaten d)
        {
            float g = 1f + 0.1f * d.geschick + Spiel.Wert(SkillEffekt.HelferGeschick);
            foreach (var id in d.kurse) { var k = Kurs.Finde(id); if (k != null) g += k.geschick; }
            return g;
        }

        public float Tempo(HelferDaten d)
        {
            float t = 1f + 0.08f * d.tempo;
            foreach (var id in d.kurse) { var k = Kurs.Finde(id); if (k != null) t += k.tempo; }
            return 2.3f * t * Spiel.Tempo(SkillEffekt.HelferTempo);
        }

        public int Tragen(HelferDaten d)
        {
            int n = 3 + d.tragen;
            foreach (var id in d.kurse) { var k = Kurs.Finde(id); if (k != null) n += k.tragen; }
            return n;
        }

        public float ThekenFaktor(HelferDaten d)
        {
            float f = 1f;
            foreach (var id in d.kurse) { var k = Kurs.Finde(id); if (k != null) f += k.theke; }
            return f;
        }

        public int TrainingKosten(HelferDaten d, Werte w) => Mathf.RoundToInt(trainingBasis * Mathf.Pow(trainingFaktor, d.Stufe(w)));

        float Rabatt => Mathf.Clamp01(Spiel.Wert(SkillEffekt.KursRabatt));
        public int KursGeld(Kurs k) => Mathf.RoundToInt(k.geld * (1f - 0.25f * Rabatt));
        public int KursXp(Kurs k) => Mathf.RoundToInt(k.xp * (1f - 0.25f * Rabatt));
        public float KursDauer(Kurs k) => k.dauer * (1f - 0.5f * Rabatt);

        public bool KursMoeglich(HelferDaten d, Kurs k) =>
            SchulungsraumDa && !d.ImKurs && !d.kurse.Contains(k.id) && d.kurse.Count >= k.braucht;

        // ---------- Aktionen ----------

        public bool Einstellen()
        {
            if (!PlatzFrei || !Spiel.I.Konto.Ausgeben(EinstellKosten)) return false;
            var d = Wuerfeln();
            daten.Add(d);
            Erzeugen(d, true);
            Fertig();
            return true;
        }

        public bool Trainieren(HelferDaten d, Werte w)
        {
            if (d.Stufe(w) >= maxStufe || !Spiel.I.Konto.Ausgeben(TrainingKosten(d, w))) return false;
            d.Erhoehen(w);
            HelferVon(d)?.Jubeln();
            Fertig();
            return true;
        }

        public bool KursStarten(HelferDaten d, Kurs k)
        {
            if (!KursMoeglich(d, k)) return false;
            if (Spiel.I.Konto.Betrag < KursGeld(k) || Spiel.I.Erfahrung.Betrag < KursXp(k)) return false;
            Spiel.I.Konto.Ausgeben(KursGeld(k));
            Spiel.I.Erfahrung.Ausgeben(KursXp(k));
            d.kursId = k.id;
            d.kursRest = KursDauer(k);
            HelferVon(d)?.Neustart();
            Fertig();
            return true;
        }

        public void KursFertig(HelferDaten d)
        {
            if (!d.ImKurs) return;
            if (!d.kurse.Contains(d.kursId)) d.kurse.Add(d.kursId);
            d.kursId = "";
            d.kursRest = 0f;
            Fertig();
        }

        public void RolleSetzen(HelferDaten d, Rolle r)
        {
            if (d.rolle == r) return;
            d.rolle = r;
            HelferVon(d)?.Neustart();
            Fertig();
        }

        public void Fertig()
        {
            Geaendert?.Invoke();
            FindFirstObjectByType<Speicher>()?.Speichern();
        }

        public Helfer HelferVon(HelferDaten d)
        {
            foreach (var h in helfer) if (h && h.Daten == d) return h;
            return null;
        }

        public int KursPlatz(HelferDaten d)
        {
            int i = 0;
            foreach (var x in daten)
            {
                if (x == d) return i;
                if (x.ImKurs) i++;
            }
            return i;
        }

        public Vector3 Warteplatz(HelferDaten d)
        {
            int i = Mathf.Max(0, daten.IndexOf(d));
            if (warteplaetze != null && warteplaetze.Length > 0) return warteplaetze[i % warteplaetze.Length].position;
            return eingang ? eingang.position : transform.position;
        }

        HelferDaten Wuerfeln()
        {
            var frei = new List<string>(Namen);
            foreach (var x in daten) frei.Remove(x.name);
            if (frei.Count == 0) frei.AddRange(Namen);
            var d = new HelferDaten
            {
                name = frei[UnityEngine.Random.Range(0, frei.Count)],
                frisur = UnityEngine.Random.Range(0, Helfer.Frisuren.Length),
                haarFarbe = UnityEngine.Random.Range(0, Helfer.HaarFarben.Length),
                hautFarbe = UnityEngine.Random.Range(0, Helfer.HautFarben.Length),
                hoodieFarbe = UnityEngine.Random.Range(0, Helfer.HoodieFarben.Length),
                muetzenFarbe = UnityEngine.Random.Range(0, Helfer.HoodieFarben.Length),
                brille = UnityEngine.Random.value < 0.3f,
                muetze = UnityEngine.Random.value < 0.18f,
                rolle = daten.Count == 0 ? Rolle.Traeger : NaechsteRolle(),
            };
            return d;
        }

        /// <summary>Neue Helfer bekommen die Rolle, die noch am wenigsten besetzt ist.</summary>
        Rolle NaechsteRolle()
        {
            var reihenfolge = new[] { Rolle.Traeger, Rolle.Werkbank, Rolle.Kasse, Rolle.Traeger, Rolle.Sammler, Rolle.Verkauf };
            var zaehler = new Dictionary<Rolle, int>();
            foreach (var x in daten) { zaehler.TryGetValue(x.rolle, out int n); zaehler[x.rolle] = n + 1; }
            var gezaehlt = new Dictionary<Rolle, int>();
            foreach (var r in reihenfolge)
            {
                gezaehlt.TryGetValue(r, out int g); gezaehlt[r] = g + 1;
                zaehler.TryGetValue(r, out int n);
                if (n < gezaehlt[r]) return r;
            }
            return Rolle.Traeger;
        }

        void Erzeugen(HelferDaten d, bool neu)
        {
            if (!helferVorlage) return;
            Vector3 p = eingang ? eingang.position : transform.position;
            var h = Instantiate(helferVorlage, p, Quaternion.identity, transform);
            h.gameObject.SetActive(true);
            h.Einrichten(d, neu);
            helfer.Add(h);
        }

        // ---------- Spielstand ----------

        public string Speichern() => JsonUtility.ToJson(new TeamStand { helfer = daten });

        public void Laden(string json)
        {
            foreach (var h in helfer) if (h) Destroy(h.gameObject);
            helfer.Clear();
            daten.Clear();
            if (string.IsNullOrEmpty(json)) { Geaendert?.Invoke(); return; }
            var s = JsonUtility.FromJson<TeamStand>(json);
            if (s?.helfer != null) daten.AddRange(s.helfer);
            foreach (var d in daten) Erzeugen(d, false);
            Geaendert?.Invoke();
        }
    }
}
