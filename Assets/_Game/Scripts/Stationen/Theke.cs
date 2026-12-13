using System.Collections.Generic;
using System.Linq;
using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Lagerung;
using ITWerkstatt.Skills;
using ITWerkstatt.UI;
using UnityEngine;

namespace ITWerkstatt.Stationen
{
    /// <summary>
    /// Verkaufstheke: Spieler legt PCs ab, Kunden kaufen sie, Geld landet auf dem Geldfeld,
    /// der Spieler sammelt es ein.
    /// </summary>
    public class Theke : MonoBehaviour
    {
        [SerializeField] SpielerZone ablageZone;
        [SerializeField] GridLager ware;
        [SerializeField] SpielerZone geldZone;
        [SerializeField] GridLager geld;
        [Tooltip("Ziel fuer eingesammeltes Geld")]
        [SerializeField] Transform kasse;
        [SerializeField] Kunde kundenVorlage;
        [SerializeField] Transform[] anreise;
        [SerializeField] Transform[] warteplaetze;
        [SerializeField] Transform[] abreise;
        [SerializeField] Color[] kundenFarben;
        [SerializeField] StationsSchild schild;

        readonly List<Kunde> schlange = new();
        readonly Dictionary<Item, int> geldWert = new();
        float spawnTimer = 1f, ablageTakt, geldTakt, zahlTimer, automatik;
        Spielwerte W => Spiel.I.Werte;

        void Update()
        {
            ware.SetzeKapazitaet(8 + Mathf.RoundToInt(Spiel.Wert(SkillEffekt.ThekenLager)));
            Ablegen();
            GeldAutomatik();
            GeldEinsammeln();
            KundenSchicken();
            Bedienen();
        }

        void Ablegen()
        {
            var sp = ablageZone.Spieler;
            if (!sp) { ablageTakt = 0f; return; }
            if (schild && sp.Anzahl > 0 && sp.AnzahlVon(ItemTyp.PC) == 0) schild.Warnen();
            ablageTakt -= Time.deltaTime;
            if (ablageTakt > 0f || ware.Voll || sp.AnzahlVon(ItemTyp.PC) == 0) return;
            var pc = sp.Abgeben(ItemTyp.PC);
            if (pc) { ware.Aufnehmen(pc); ablageTakt = W.uebergabeTakt / Spiel.Tempo(SkillEffekt.UebergabeTempo); }
        }

        void GeldAutomatik()
        {
            float rate = Spiel.Wert(SkillEffekt.GeldAutomatik);
            if (rate <= 0f) return;
            automatik += rate * Time.deltaTime;
            if (automatik < 1f) return;
            automatik -= 1f;
            var b = geld.Abgeben(ItemTyp.Geld);
            if (b) InKasse(b);
        }

        void GeldEinsammeln()
        {
            var sp = geldZone.Spieler;
            if (!sp) return;
            geldTakt -= Time.deltaTime;
            if (geldTakt > 0f) return;
            var b = geld.Abgeben(ItemTyp.Geld);
            if (!b) return;
            geldTakt = 0.04f;
            InKasse(b, sp);
        }

        void InKasse(Item b, Traeger sp = null)
        {
            int wert = geldWert.TryGetValue(b, out var w) ? w : W.geldProBuendel;
            geldWert.Remove(b);
            Vector3 ziel = kasse ? kasse.position : (sp ? sp.transform.position + Vector3.up * 1.1f : transform.position);
            StartCoroutine(Flug.Fliege(b, () => ziel, () => b.transform.rotation, 0.3f, 0.7f, () =>
            {
                Spiel.I.Konto.Einzahlen(wert);
                Spiel.I.Katalog.Freigeben(b);
                if (kasse) StartCoroutine(Flug.Ploppen(kasse, 0.12f, 0.12f));
            }));
        }

        /// <summary>Warteplatz i; hinter dem letzten festen Platz verlaengert sich die Schlange in derselben Richtung.</summary>
        Vector3 Warteplatz(int i)
        {
            int n = warteplaetze.Length;
            if (i < n) return warteplaetze[i].position;
            Vector3 schritt = n > 1 ? warteplaetze[n - 1].position - warteplaetze[n - 2].position : Vector3.back * 0.85f;
            return warteplaetze[n - 1].position + schritt * (i - n + 1);
        }

        void KundenSchicken()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f || schlange.Count >= W.maxKunden + Mathf.RoundToInt(Spiel.Wert(SkillEffekt.MaxKunden))) return;
            spawnTimer = W.kundenIntervall / (1f + Spiel.Wert(SkillEffekt.KundenAndrang)) * Random.Range(0.8f, 1.25f);
            var k = Instantiate(kundenVorlage, anreise[0].position, anreise[0].rotation, transform.parent);
            k.gameObject.SetActive(true);
            k.Einrichten(W.kundenTempo * (1f + Spiel.Wert(SkillEffekt.KundenTempo)) * Random.Range(0.9f, 1.1f), kundenFarben.Length > 0 ? kundenFarben[Random.Range(0, kundenFarben.Length)] : Color.white);
            schlange.Add(k);
            int platz = schlange.Count - 1;
            k.GeheZu(anreise.Skip(1).Select(t => t.position).Append(Warteplatz(platz)), transform.position);
        }

        void Bedienen()
        {
            if (schlange.Count == 0) return;
            var k = schlange[0];
            if (!k.AmZiel) return;
            if (k.Ware == null)
            {
                var pc = ware.Abgeben(ItemTyp.PC);
                if (!pc) return;
                k.NimmWare(pc);
                zahlTimer = 0.45f / (1f + Spiel.Wert(SkillEffekt.BedienTempo));
                return;
            }
            zahlTimer -= Time.deltaTime;
            if (zahlTimer > 0f) return;

            int preis = Mathf.RoundToInt(W.pcPreis * (1f + Spiel.Wert(SkillEffekt.Verkaufspreis)));
            // "Garantie": Chance auf Trinkgeld (halber Preis obendrauf)
            if (Random.value < Spiel.Wert(SkillEffekt.Trinkgeld)) preis += Mathf.RoundToInt(W.pcPreis * 0.5f);
            // "Glueckstreffer": Chance auf doppelten Erloes
            if (Random.value < Spiel.Wert(SkillEffekt.GeldSegen)) preis *= 2;
            int buendel = Mathf.Max(1, Mathf.CeilToInt(preis / (float)Mathf.Max(1, W.geldProBuendel)));
            int rest = preis;
            for (int i = 0; i < buendel; i++)
            {
                var b = Spiel.I.Katalog.Erzeuge(ItemTyp.Geld, k.Haende.position, Quaternion.identity);
                int anteil = i == buendel - 1 ? rest : preis / buendel;
                rest -= anteil;
                geldWert[b] = anteil;
                geld.Aufnehmen(b);
            }
            Spiel.I.XpGeben(W.xpVerkauf);

            schlange.RemoveAt(0);
            k.GeheZu(abreise.Select(t => t.position), null, () =>
            {
                if (k.Ware) Spiel.I.Katalog.Freigeben(k.Ware);
                Destroy(k.gameObject);
            });
            for (int i = 0; i < schlange.Count; i++)
                schlange[i].GeheZu(new[] { Warteplatz(i) }, transform.position);
        }
    }
}
