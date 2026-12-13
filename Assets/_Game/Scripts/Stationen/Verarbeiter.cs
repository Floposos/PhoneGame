using System.Collections;
using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Lagerung;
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

        /// <summary>Wird spaeter von Skills wie "Akkuschrauber" erhoeht.</summary>
        public float TempoMultiplikator { get; set; } = 1f;

        float ablageTakt, abholTakt, fortschritt;
        bool arbeitet;

        Spielwerte W => Spiel.I.Werte;
        int EingabeProZyklus => art == Art.Bauen ? W.bauteileProPC : 1;
        int AusgabeProZyklus => art == Art.Zerlegen ? W.bauteileProSchrott : 1;
        float Dauer => (art == Art.Zerlegen ? W.zerlegenDauer : W.bauenDauer) / Mathf.Max(0.1f, TempoMultiplikator);

        void Start()
        {
            eingang.SetzeKapazitaet(W.werkbankLager);
            ausgang.SetzeKapazitaet(W.werkbankLager);
        }

        void Update()
        {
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
            var spieler = eingangsZone.Spieler;
            if (!spieler) { ablageTakt = 0f; return; }
            if (schild && spieler.Anzahl > 0 && spieler.AnzahlVon(eingabeTyp) == 0) schild.Warnen();
            ablageTakt -= Time.deltaTime;
            if (ablageTakt > 0f || eingang.Voll || spieler.AnzahlVon(eingabeTyp) == 0) return;
            var it = spieler.Abgeben(eingabeTyp);
            if (it) { eingang.Aufnehmen(it); ablageTakt = W.uebergabeTakt; }
        }

        void Abholen()
        {
            var spieler = ausgangsZone.Spieler;
            if (!spieler) { abholTakt = 0f; return; }
            abholTakt -= Time.deltaTime;
            if (abholTakt > 0f || ausgang.AnzahlVon(ausgabeTyp) == 0 || !spieler.Akzeptiert(ausgabeTyp)) return;
            var it = ausgang.Abgeben(ausgabeTyp);
            if (it) { spieler.Aufnehmen(it); abholTakt = W.uebergabeTakt; }
        }

        void Produzieren()
        {
            if (!arbeitet)
            {
                if (eingang.AnzahlVon(eingabeTyp) < EingabeProZyklus) return;
                if (ausgang.Anzahl + AusgabeProZyklus > ausgang.Kapazitaet) return;
                for (int i = 0; i < EingabeProZyklus; i++)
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
            for (int i = 0; i < AusgabeProZyklus; i++)
                ausgang.Aufnehmen(Spiel.I.Katalog.Erzeuge(ausgabeTyp, arbeitsPunkt.position, arbeitsPunkt.rotation));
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
