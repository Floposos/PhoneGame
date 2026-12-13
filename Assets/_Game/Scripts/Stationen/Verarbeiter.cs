using System.Collections;
using System.Collections.Generic;
using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Lagerung;
using ITWerkstatt.Skills;
using UnityEngine;
using ITWerkstatt.UI;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ITWerkstatt.Stationen
{
    /// <summary>
    /// Werkbank: Spieler legt Eingangsware ab und holt fertige Ware ab.
    /// Die Bank arbeitet von selbst, solange Eingang da ist und der Ausgang Platz hat.
    /// </summary>
    public class Verarbeiter : MonoBehaviour
    {
        public enum Art { Zerlegen, Bauen }

        [SerializeField] Art art;
        [Tooltip("Hier legt der Spieler Eingangsware ab")]
        [FormerlySerializedAs("zone")] [SerializeField] SpielerZone eingangsZone;
        [Tooltip("Hier holt der Spieler fertige Ware ab")]
        [SerializeField] SpielerZone ausgangsZone;
        [SerializeField] GridLager eingang;
        [SerializeField] GridLager ausgang;
        [SerializeField] ItemTyp eingabeTyp;
        [SerializeField] ItemTyp ausgabeTyp;
        [SerializeField] Transform arbeitsPunkt;
        [SerializeField] Image fortschrittsAnzeige;
        [SerializeField] CanvasGroup anzeigeGruppe;
        [SerializeField] StationsSchild schild;

        public static readonly List<Verarbeiter> Alle = new();

        /// <summary>Wird spaeter von Skills wie "Akkuschrauber" erhoeht.</summary>
        public float TempoMultiplikator { get; set; } = 1f;

        public Art Sorte => art;
        public SpielerZone EingangsZone => eingangsZone;
        public SpielerZone AusgangsZone => ausgangsZone;
        public GridLager Eingang => eingang;
        public GridLager Ausgang => ausgang;
        public ItemTyp EingabeTyp => eingabeTyp;
        public ItemTyp AusgabeTyp => ausgabeTyp;
        public Transform ArbeitsPunkt => arbeitsPunkt;
        /// <summary>Wo ein Helfer an der Bank steht (zwischen Ablage und Abholfeld).</summary>
        public Vector3 HelferPlatz => new Vector3(arbeitsPunkt.position.x, 0f, (eingangsZone.transform.position.z + arbeitsPunkt.position.z) * 0.5f);

        /// <summary>Ein Helfer an der Bank meldet sich regelmaessig mit seinem Bonus.</summary>
        public void HelferArbeitet(object wer, float bonus)
        {
            helferWer = wer; helferBonus = bonus; helferBis = Time.time + 0.5f;
        }
        public object Helfer => Time.time < helferBis ? helferWer : null;
        float HelferFaktor => Time.time < helferBis ? 1f + helferBonus : 1f;

        object helferWer;
        float helferBonus, helferBis;
        readonly Dictionary<Traeger, float> ablageTakte = new(), abholTakte = new();
        float fortschritt;
        bool arbeitet;

        Spielwerte W => Spiel.I.Werte;
        int EingabeProZyklus => art == Art.Bauen ? W.bauteileProPC : 1;
        int AusgabeProZyklus => art == Art.Zerlegen ? W.bauteileProSchrott : 1;
        float Dauer => (art == Art.Zerlegen ? W.zerlegenDauer : W.bauenDauer)
            / Mathf.Max(0.1f, TempoMultiplikator * HelferFaktor * Spiel.Tempo(art == Art.Zerlegen ? SkillEffekt.ZerlegenTempo : SkillEffekt.BauenTempo));
        float Takt => W.uebergabeTakt / Spiel.Tempo(SkillEffekt.UebergabeTempo);

        void OnEnable() => Alle.Add(this);
        void OnDisable() => Alle.Remove(this);

        void Start()
        {
            eingang.SetzeKapazitaet(W.werkbankLager);
            ausgang.SetzeKapazitaet(W.werkbankLager);
        }

        void Update()
        {
            int lager = W.werkbankLager + Mathf.RoundToInt(Spiel.Wert(SkillEffekt.WerkbankLager));
            eingang.SetzeKapazitaet(lager);
            ausgang.SetzeKapazitaet(lager);
            Austauschen();
            Produzieren();
            if (fortschrittsAnzeige) fortschrittsAnzeige.fillAmount = arbeitet ? fortschritt / Dauer : 0f;
            if (anzeigeGruppe) anzeigeGruppe.alpha = Mathf.MoveTowards(anzeigeGruppe.alpha, arbeitet ? 1f : 0f, Time.deltaTime * 5f);
        }

        void Austauschen()
        {
            Ablegen();
            Abholen();
        }

        void Ablegen()
        {
            foreach (var sp in eingangsZone.Alle)
            {
                if (schild && !sp.IstHelfer && sp.Anzahl > 0 && sp.AnzahlVon(eingabeTyp) == 0) schild.Warnen();
                ablageTakte.TryGetValue(sp, out float takt);
                takt -= Time.deltaTime;
                if (takt <= 0f && !eingang.Voll && sp.AnzahlVon(eingabeTyp) > 0)
                {
                    var it = sp.Abgeben(eingabeTyp);
                    if (it) { eingang.Aufnehmen(it); takt = Takt; }
                }
                ablageTakte[sp] = Mathf.Max(takt, 0f);
            }
            if (eingangsZone.Alle.Count == 0) ablageTakte.Clear();
        }

        void Abholen()
        {
            foreach (var sp in ausgangsZone.Alle)
            {
                abholTakte.TryGetValue(sp, out float takt);
                takt -= Time.deltaTime;
                if (takt <= 0f && ausgang.AnzahlVon(ausgabeTyp) > 0 && sp.Akzeptiert(ausgabeTyp))
                {
                    var it = ausgang.Abgeben(ausgabeTyp);
                    if (it) { sp.Aufnehmen(it); takt = Takt; }
                }
                abholTakte[sp] = Mathf.Max(takt, 0f);
            }
            if (ausgangsZone.Alle.Count == 0) abholTakte.Clear();
        }

        void Produzieren()
        {
            if (!arbeitet)
            {
                if (eingang.AnzahlVon(eingabeTyp) < EingabeProZyklus) return;
                if (ausgang.Anzahl + AusgabeProZyklus > ausgang.Kapazitaet) return;
                int verbrauch = EingabeProZyklus;
                // "Sparsam": Chance, beim Bauen eine Platine weniger zu brauchen
                if (art == Art.Bauen && verbrauch > 1 && Random.value < Spiel.Wert(SkillEffekt.MaterialSparen)) verbrauch--;
                for (int i = 0; i < verbrauch; i++)
                {
                    var it = eingang.Abgeben(eingabeTyp);
                    if (it) StartCoroutine(Verbrauchen(it));
                }
                arbeitet = true;
                fortschritt = 0f;
                return;
            }
            fortschritt += Time.deltaTime;
            if (fortschritt < Dauer) return;
            arbeitet = false;
            int menge = AusgabeProZyklus;
            // "Ersatzteilauge": Chance auf ein Teil extra beim Zerlegen
            if (art == Art.Zerlegen && Random.value < Spiel.Wert(SkillEffekt.BonusTeil)) menge++;
            if (art == Art.Bauen && Random.value < Spiel.Wert(SkillEffekt.BauenDoppelt)) menge++;
            for (int i = 0; i < menge && !ausgang.Voll; i++)
                ausgang.Aufnehmen(Spiel.I.Katalog.Erzeuge(ausgabeTyp, arbeitsPunkt.position, arbeitsPunkt.rotation));
            Spiel.I.XpGeben(art == Art.Zerlegen ? W.xpZerlegen : W.xpBauen);
        }

        IEnumerator Verbrauchen(Item it)
        {
            yield return Flug.Fliege(it, () => arbeitsPunkt.position, () => arbeitsPunkt.rotation, 0.22f, 0.4f, null);
            float z = 0f;
            while (z < 1f)
            {
                z += Time.deltaTime / 0.15f;
                it.transform.localScale = Vector3.one * Mathf.Max(0f, 1f - z);
                yield return null;
            }
            Spiel.I.Katalog.Freigeben(it);
        }
    }
}
