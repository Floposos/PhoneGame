using System.Collections.Generic;
using System.Linq;
using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Lagerung;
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
        float spawnTimer = 1f, ablageTakt, geldTakt, zahlTimer;
        Spielwerte W => Spiel.I.Werte;

        void Update()
        {
            Ablegen();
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
            if (pc) { ware.Aufnehmen(pc); ablageTakt = W.uebergabeTakt; }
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
            int wert = W.geldProBuendel;
            Vector3 ziel = kasse ? kasse.position : sp.transform.position + Vector3.up * 1.1f;
            StartCoroutine(Flug.Fliege(b, () => ziel, () => b.transform.rotation, 0.3f, 0.7f, () =>
            {
                Spiel.I.Konto.Einzahlen(wert);
                Spiel.I.Katalog.Freigeben(b);
                if (kasse) StartCoroutine(Flug.Ploppen(kasse, 0.12f, 0.12f));
            }));
        }

        void KundenSchicken()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f || schlange.Count >= Mathf.Min(W.maxKunden, warteplaetze.Length)) return;
            spawnTimer = W.kundenIntervall * Random.Range(0.8f, 1.25f);
            var k = Instantiate(kundenVorlage, anreise[0].position, anreise[0].rotation, transform.parent);
            k.gameObject.SetActive(true);
            k.Einrichten(W.kundenTempo * Random.Range(0.9f, 1.1f), kundenFarben.Length > 0 ? kundenFarben[Random.Range(0, kundenFarben.Length)] : Color.white);
            schlange.Add(k);
            int platz = schlange.Count - 1;
            k.GeheZu(anreise.Skip(1).Select(t => t.position).Append(warteplaetze[platz].position), transform.position);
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
                zahlTimer = 0.45f;
                return;
            }
            zahlTimer -= Time.deltaTime;
            if (zahlTimer > 0f) return;

            int buendel = Mathf.Max(1, W.pcPreis / Mathf.Max(1, W.geldProBuendel));
            for (int i = 0; i < buendel; i++)
                geld.Aufnehmen(Spiel.I.Katalog.Erzeuge(ItemTyp.Geld, k.Haende.position, Quaternion.identity));

            schlange.RemoveAt(0);
            k.GeheZu(abreise.Select(t => t.position), null, () =>
            {
                if (k.Ware) Spiel.I.Katalog.Freigeben(k.Ware);
                Destroy(k.gameObject);
            });
            for (int i = 0; i < schlange.Count; i++)
                schlange[i].GeheZu(new[] { warteplaetze[i].position }, transform.position);
        }
    }
}
