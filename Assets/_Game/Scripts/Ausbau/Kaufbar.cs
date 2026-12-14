using System.Collections;
using System.Collections.Generic;
using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Skills;
using ITWerkstatt.Stationen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ITWerkstatt.Ausbau
{
    /// <summary>
    /// Etwas, das man mit Geld kauft: Station, Anbau, Deko oder Tor.
    /// Solange es nicht gekauft ist, liegt ein Kauffeld am Boden. Steht der Spieler darauf,
    /// fliesst Geld hinein (auch in Raten). Ist der Preis erreicht, erscheint das Gekaufte.
    /// </summary>
    public class Kaufbar : MonoBehaviour
    {
        [SerializeField] string id;
        [SerializeField] string anzeigeName;
        [SerializeField] int preis = 100;
        [Tooltip("Erst sichtbar, wenn dieses Kaufbare gekauft ist")]
        [SerializeField] Kaufbar voraussetzung;
        [SerializeField] bool vonAnfangGekauft;
        [Tooltip("Spielstaende von vor dem Ausbau-System bekommen dies geschenkt")]
        [SerializeField] bool inAltstandGekauft;

        [Header("Wirkung")]
        [SerializeField] GameObject[] einblenden;
        [SerializeField] GameObject[] ausblenden;
        [SerializeField] SkillEffekt bonusEffekt;
        [SerializeField] float bonusWert;

        [Header("Kauffeld")]
        [SerializeField] SpielerZone zone;
        [SerializeField] GameObject feld;
        [SerializeField] TMP_Text preisText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] Image fuellung;

        public static readonly List<Kaufbar> Alle = new();
        /// <summary>Etwas wurde gekauft oder aus dem Spielstand gesetzt (z. B. NavMesh neu bauen).</summary>
        public static event System.Action<Kaufbar> Veraendert;

        public string Id => id;
        public bool InAltstandGekauft => inAltstandGekauft;
        public bool Gekauft { get; private set; }
        public long Bezahlt { get; private set; }
        public bool Sichtbar => !Gekauft && (voraussetzung == null || voraussetzung.Gekauft);

        float takt;

        void Awake()
        {
            Gekauft = vonAnfangGekauft;
            Alle.Add(this);
        }

        void OnDestroy() => Alle.Remove(this);

        void Start()
        {
            if (nameText) nameText.text = anzeigeName;
            Anwenden(false);
        }

        /// <summary>Vom Speicherstand gesetzt.</summary>
        public void Setzen(bool gekauft, long bezahlt)
        {
            Gekauft = gekauft;
            Bezahlt = gekauft ? preis : Mathf.Clamp((int)bezahlt, 0, preis);
            Anwenden(false);
            Veraendert?.Invoke(this);
        }

        void Update()
        {
            bool sichtbar = Sichtbar;
            if (feld && feld.activeSelf != sichtbar) feld.SetActive(sichtbar);
            if (!sichtbar) return;
            if (fuellung) fuellung.fillAmount = Mathf.MoveTowards(fuellung.fillAmount, (float)Bezahlt / preis, Time.deltaTime * 2f);
            if (preisText) preisText.text = GeldText(preis - Bezahlt);

            var sp = zone ? zone.Spieler : null;
            if (!sp) { takt = 0.25f; return; }
            takt -= Time.deltaTime;
            if (takt > 0f) return;
            takt = 0.06f;

            var konto = Spiel.I.Konto;
            long rest = preis - Bezahlt;
            long rate = System.Math.Min(System.Math.Min(System.Math.Max(1, Mathf.CeilToInt(preis / 30f)), rest), konto.Betrag);
            if (rate <= 0 || !konto.Ausgeben(rate)) return;
            Bezahlt += rate;
            StartCoroutine(GeldFlug(sp.transform.position + Vector3.up * 1.2f));
            if (Bezahlt >= preis) Kaufen();
        }

        void Kaufen()
        {
            Gekauft = true;
            Bezahlt = preis;
            Anwenden(true);
            Veraendert?.Invoke(this);
            var sp = FindFirstObjectByType<Speicher>();
            if (sp) sp.Speichern();
        }

        void Anwenden(bool animiert)
        {
            foreach (var g in einblenden)
            {
                if (!g) continue;
                bool vorher = g.activeSelf;
                g.SetActive(Gekauft);
                if (animiert && Gekauft && !vorher) StartCoroutine(Aufploppen(g.transform));
            }
            foreach (var g in ausblenden) if (g) g.SetActive(!Gekauft);
            if (feld) feld.SetActive(Sichtbar);
            if (bonusEffekt != SkillEffekt.Keiner && Spiel.I != null)
                Spiel.I.Skills.SetzeExtern("ausbau:" + id, bonusEffekt, Gekauft ? bonusWert : 0f);
        }

        IEnumerator GeldFlug(Vector3 von)
        {
            var b = Spiel.I.Katalog.Erzeuge(ItemTyp.Geld, von, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            Vector3 ziel = (feld ? feld.transform.position : transform.position) + Vector3.up * 0.1f;
            yield return Flug.Fliege(b, () => ziel, () => b.transform.rotation, 0.25f, 0.8f, null);
            Spiel.I.Katalog.Freigeben(b);
        }

        static IEnumerator Aufploppen(Transform t)
        {
            Vector3 ziel = t.localScale;
            float z = 0f;
            while (z < 1f)
            {
                z = Mathf.Min(1f, z + Time.deltaTime / 0.45f);
                // Ueberschwingen wie eine Feder
                float s = 1f - Mathf.Pow(1f - z, 3f) + Mathf.Sin(z * Mathf.PI) * 0.18f;
                t.localScale = ziel * Mathf.Max(0.01f, s);
                yield return null;
            }
            t.localScale = ziel;
        }

        public static string GeldText(long betrag) => "€ " + UI.GeldAnzeige.Format(betrag);
    }
}
