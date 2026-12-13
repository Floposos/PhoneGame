using System.Collections;
using System.Collections.Generic;
using ITWerkstatt.Items;
using ITWerkstatt.Lagerung;
using ITWerkstatt.Spieler;
using ITWerkstatt.Stationen;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace ITWerkstatt.Personal
{
    /// <summary>
    /// Ein Helfer: laeuft per NavMesh, traegt ueber denselben Traeger wie der Spieler
    /// und erledigt je nach Rolle eine Aufgabe. Stationen erkennen ihn ueber ihre SpielerZonen.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Helfer : MonoBehaviour, IBeweger
    {
        public static readonly string[] Frisuren = { "Haar_Kurz", "Haar_Bob", "Haar_Dutt", "Haar_Zopf", "Haar_Locken", "Haar_Stachel" };
        public static readonly Color[] HaarFarben = { Hex("4A2F22"), Hex("22201F"), Hex("E8C25A"), Hex("C4512C"), Hex("B9B9C2"), Hex("3A7BD5"), Hex("E36FA7") };
        public static readonly Color[] HautFarben = { Hex("F6D1B3"), Hex("E8B48F"), Hex("C68B62"), Hex("8D5A3B"), Hex("5E3A26") };
        public static readonly Color[] HoodieFarben = { Hex("F28C28"), Hex("3FB37F"), Hex("8E6CD8"), Hex("24B3B3"), Hex("E25555"), Hex("F2C230"), Hex("5C6B80") };

        [SerializeField] Traeger traeger;
        [SerializeField] Transform modell;
        [SerializeField] TMP_Text namensText;
        [SerializeField] TMP_Text statusText;
        [SerializeField] Transform schild;

        NavMeshAgent agent;
        Coroutine gehirn;
        Camera kamera;

        public HelferDaten Daten { get; private set; }
        public string Status { get; private set; } = "";
        /// <summary>Wohin der Helfer gerade will (damit sich zwei nicht dasselbe vornehmen).</summary>
        public object Ziel { get; private set; }

        public Vector3 Geschwindigkeit => agent ? agent.velocity : Vector3.zero;
        public float MaxTempo => agent ? Mathf.Max(0.1f, agent.speed) : 1f;
        public Traeger Traeger => traeger;

        Team T => Team.I;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            traeger.IstHelfer = true;
            traeger.SetzeBeweger(this);
        }

        public void Einrichten(HelferDaten d, bool neu)
        {
            Daten = d;
            name = "Helfer_" + d.name;
            Aussehen();
            if (namensText) namensText.text = d.name;
            NavMeshNeu();
            if (neu) Jubeln();
            Neustart();
        }

        public void NavMeshNeu()
        {
            if (!agent) return;
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
            {
                if (!agent.enabled) agent.enabled = true;
                agent.Warp(hit.position);
            }
        }

        public void Neustart()
        {
            if (gehirn != null) StopCoroutine(gehirn);
            Ziel = null;
            agent.updateRotation = true;
            gehirn = StartCoroutine(Denken());
        }

        void Update()
        {
            if (Daten == null || T == null) return;
            agent.speed = T.Tempo(Daten);
            agent.acceleration = agent.speed * 4f;
            traeger.HelferKapazitaet = T.Tragen(Daten);
            traeger.GeldBonus = Daten.rolle == Rolle.Kasse ? 0.05f * T.Geschick(Daten) * T.ThekenFaktor(Daten) : 0f;
            if (statusText) statusText.text = Status;
        }

        void LateUpdate()
        {
            if (!schild) return;
            if (!kamera) kamera = Camera.main;
            if (kamera) schild.rotation = kamera.transform.rotation;
        }

        // ---------- Aussehen ----------

        void Aussehen()
        {
            if (!modell) return;
            var d = Daten;
            foreach (var f in Frisuren)
            {
                var t = Finde(modell, f);
                if (t) t.gameObject.SetActive(false);
            }
            string frisur = Frisuren[Mathf.Clamp(d.frisur, 0, Frisuren.Length - 1)];
            // Unter der Muetze passt nur kurzes Haar (Zopf und Bob schauen raus)
            if (d.muetze && (frisur == "Haar_Dutt" || frisur == "Haar_Locken" || frisur == "Haar_Stachel")) frisur = "Haar_Kurz";
            var haar = Finde(modell, frisur);
            if (haar) haar.gameObject.SetActive(true);
            var brille = Finde(modell, "Brille");
            if (brille) brille.gameObject.SetActive(d.brille);
            var muetze = Finde(modell, "Muetze");
            if (muetze) muetze.gameObject.SetActive(d.muetze);

            Color haarF = HaarFarben[Mathf.Clamp(d.haarFarbe, 0, HaarFarben.Length - 1)];
            Color hautF = HautFarben[Mathf.Clamp(d.hautFarbe, 0, HautFarben.Length - 1)];
            Color hoodie = HoodieFarben[Mathf.Clamp(d.hoodieFarbe, 0, HoodieFarben.Length - 1)];
            Color muetzeF = HoodieFarben[Mathf.Clamp(d.muetzenFarbe, 0, HoodieFarben.Length - 1)];
            var mpb = new MaterialPropertyBlock();
            foreach (var r in modell.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    string n = mats[i].name;
                    Color? c = null;
                    if (r.name == "Muetze") c = muetzeF;
                    else if (n.StartsWith("P_hoodie2")) c = hoodie * 0.78f;
                    else if (n.StartsWith("P_hoodie")) c = hoodie;
                    else if (n.StartsWith("P_skin")) c = hautF;
                    else if (n.StartsWith("P_hair")) c = haarF;
                    if (c == null) continue;
                    var farbe = c.Value; farbe.a = 1f;
                    mpb.Clear();
                    mpb.SetColor("_BaseColor", farbe);
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }

        static Transform Finde(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var f = Finde(c, n); if (f) return f; }
            return null;
        }

        public void Jubeln() => StartCoroutine(Hopsen());

        IEnumerator Hopsen()
        {
            if (!modell) yield break;
            float z = 0f;
            Vector3 b = modell.localScale;
            while (z < 1f)
            {
                z = Mathf.Min(1f, z + Time.deltaTime / 0.4f);
                float s = Mathf.Sin(z * Mathf.PI);
                modell.localScale = new Vector3(b.x * (1f - s * 0.12f), b.y * (1f + s * 0.25f), b.z * (1f - s * 0.12f));
                yield return null;
            }
            modell.localScale = b;
        }

        // ---------- Gehirn ----------

        IEnumerator Denken()
        {
            yield return null;
            while (true)
            {
                if (!agent.isOnNavMesh) { NavMeshNeu(); yield return new WaitForSeconds(0.5f); continue; }
                if (Daten.ImKurs) { yield return ImKurs(); continue; }
                switch (Daten.rolle)
                {
                    case Rolle.Werkbank: yield return AnDerBank(); break;
                    case Rolle.Kasse: yield return AnDerKasse(); break;
                    case Rolle.Verkauf: yield return HinterDerTheke(); break;
                    case Rolle.Sammler: yield return Sammeln(); break;
                    default: yield return Tragen(); break;
                }
            }
        }

        IEnumerator Gehe(Vector3 ziel, float maxZeit = 25f)
        {
            agent.updateRotation = true;
            if (!NavMesh.SamplePosition(ziel, out var hit, 1.5f, NavMesh.AllAreas)) { yield return new WaitForSeconds(0.5f); yield break; }
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            float t = 0f;
            while (t < maxZeit)
            {
                t += Time.deltaTime;
                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.05f) break;
                yield return null;
            }
        }

        IEnumerator Drehen(Vector3 richtung)
        {
            agent.updateRotation = false;
            richtung.y = 0f;
            if (richtung.sqrMagnitude < 0.001f) yield break;
            var ziel = Quaternion.LookRotation(richtung);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(transform.rotation, ziel, 1f - Mathf.Exp(-12f * Time.deltaTime));
                yield return null;
            }
        }

        static Vector3 Mitte(SpielerZone z)
        {
            var c = z.GetComponent<Collider>();
            var p = c ? c.bounds.center : z.transform.position;
            p.y = 0f;
            return p;
        }

        int Andere(object ziel)
        {
            int n = 0;
            foreach (var h in T.Alle) if (h && h != this && h.Ziel == ziel) n++;
            return n;
        }

        IEnumerator Warten(string text, float sek = 1f)
        {
            Ziel = null;
            Status = text;
            yield return Gehe(T.Warteplatz(Daten), 10f);
            yield return new WaitForSeconds(sek);
        }

        // ---------- Tragen ----------

        IEnumerator Tragen()
        {
            if (traeger.Anzahl > 0) { yield return Abliefern(); yield break; }

            // 1. Fertige PCs zur Theke, 2. Platinen zur Baubank, 3. Schrott holen
            Verarbeiter quelle = null;
            float beste = 0f;
            if (FreieTheke() != null) Pruefe(Verarbeiter.Art.Bauen, 3f, ref quelle, ref beste);
            if (FreieBank(Verarbeiter.Art.Bauen) != null) Pruefe(Verarbeiter.Art.Zerlegen, 2f, ref quelle, ref beste);
            if (quelle != null)
            {
                Ziel = quelle;
                Status = quelle.Sorte == Verarbeiter.Art.Bauen ? "holt PCs" : "holt Platinen";
                yield return Abholen(quelle.AusgangsZone, () => quelle.Ausgang.AnzahlVon(quelle.AusgabeTyp) > 0);
                yield break;
            }
            if (FreieBank(Verarbeiter.Art.Zerlegen) != null && Quelle.Alle.Count > 0)
            {
                var q = Quelle.Alle[0];
                Ziel = q;
                Status = "holt Schrott";
                yield return Abholen(q.Zone, () => true);
                yield break;
            }
            yield return Warten("hat nichts zu tun");
        }

        void Pruefe(Verarbeiter.Art art, float gewicht, ref Verarbeiter quelle, ref float beste)
        {
            foreach (var v in Verarbeiter.Alle)
            {
                if (v.Sorte != art) continue;
                int n = v.Ausgang.AnzahlVon(v.AusgabeTyp);
                if (n == 0) continue;
                float wert = gewicht + n * 0.5f - Andere(v) * 3f - Vector3.Distance(transform.position, v.transform.position) * 0.1f;
                if (quelle == null || wert > beste) { quelle = v; beste = wert; }
            }
        }

        IEnumerator Abholen(SpielerZone zone, System.Func<bool> nochWasDa)
        {
            yield return Gehe(Mitte(zone));
            float t = 0f, leer = 0f;
            while (t < 8f && !traeger.Voll)
            {
                t += Time.deltaTime;
                leer = nochWasDa() ? 0f : leer + Time.deltaTime;
                if (leer > 0.6f) break;
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            if (traeger.Anzahl > 0) yield return Abliefern();
        }

        IEnumerator Abliefern()
        {
            var typ = ObersterTyp();
            SpielerZone zone = null;
            System.Func<bool> nimmtNoch = null;
            if (typ == ItemTyp.PC)
            {
                var th = FreieTheke();
                if (th) { zone = th.AblageZone; nimmtNoch = () => !th.Ware.Voll; Ziel = th; }
                Status = "bringt PCs zur Theke";
            }
            else if (typ == ItemTyp.Schrott || typ == ItemTyp.Bauteil)
            {
                var art = typ == ItemTyp.Schrott ? Verarbeiter.Art.Zerlegen : Verarbeiter.Art.Bauen;
                var v = FreieBank(art);
                if (v) { zone = v.EingangsZone; nimmtNoch = () => !v.Eingang.Voll; Ziel = v.Eingang; }
                Status = typ == ItemTyp.Schrott ? "bringt Schrott" : "bringt Platinen";
            }
            if (zone == null) { yield return Warten("weiß nicht wohin damit", 1.5f); yield break; }
            yield return Gehe(Mitte(zone));
            float t = 0f, voll = 0f;
            while (t < 10f && traeger.AnzahlVon(typ) > 0)
            {
                t += Time.deltaTime;
                voll = nimmtNoch() ? 0f : voll + Time.deltaTime;
                if (voll > 1.2f) break;
                yield return null;
            }
            Ziel = null;
        }

        ItemTyp ObersterTyp()
        {
            foreach (ItemTyp t in new[] { ItemTyp.PC, ItemTyp.Bauteil, ItemTyp.Schrott, ItemTyp.Geld })
                if (traeger.AnzahlVon(t) > 0) return t;
            return ItemTyp.Schrott;
        }

        Theke FreieTheke()
        {
            Theke beste = null;
            float wert = float.MinValue;
            foreach (var th in Theke.Alle)
            {
                if (th.Ware.Voll) continue;
                float w = -th.Ware.Anzahl - Vector3.Distance(transform.position, th.transform.position) * 0.1f;
                if (w > wert) { wert = w; beste = th; }
            }
            return beste;
        }

        Verarbeiter FreieBank(Verarbeiter.Art art)
        {
            Verarbeiter beste = null;
            float wert = float.MinValue;
            foreach (var v in Verarbeiter.Alle)
            {
                if (v.Sorte != art || v.Eingang.Voll) continue;
                float w = -v.Eingang.Anzahl - Andere(v.Eingang) * 2f - Vector3.Distance(transform.position, v.transform.position) * 0.1f;
                if (w > wert) { wert = w; beste = v; }
            }
            return beste;
        }

        // ---------- Sammeln ----------

        IEnumerator Sammeln()
        {
            if (traeger.Voll) { yield return Abliefern(); yield break; }
            LoseItem ziel = null;
            float beste = float.MaxValue;
            foreach (var l in LoseItem.Alle)
            {
                if (!l || !l.Frei || !traeger.Akzeptiert(l.Typ) || Andere(l) > 0) continue;
                float d = Vector3.Distance(transform.position, l.transform.position);
                if (d < beste) { beste = d; ziel = l; }
            }
            if (ziel == null)
            {
                if (traeger.Anzahl > 0) { yield return Abliefern(); yield break; }
                yield return Tragen();
                yield break;
            }
            Ziel = ziel;
            Status = "sammelt Teile auf";
            var p = ziel.transform.position; p.y = 0f;
            yield return Gehe(p, 15f);
            yield return new WaitForSeconds(0.15f);
            Ziel = null;
        }

        // ---------- Feste Plaetze ----------

        IEnumerator AnDerBank()
        {
            if (traeger.Anzahl > 0) { yield return Abliefern(); yield break; }
            Verarbeiter bank = null;
            float beste = float.MaxValue;
            foreach (var v in Verarbeiter.Alle)
            {
                if (Andere(v) > 0) continue;
                float d = Vector3.Distance(transform.position, v.transform.position);
                if (d < beste) { beste = d; bank = v; }
            }
            if (bank == null) { yield return Tragen(); yield break; }
            Ziel = bank;
            Status = bank.Sorte == Verarbeiter.Art.Zerlegen ? "zerlegt mit" : "baut mit";
            yield return Gehe(bank.HelferPlatz);
            yield return Drehen(bank.ArbeitsPunkt.position - transform.position);
            while (bank && bank.isActiveAndEnabled && Daten.rolle == Rolle.Werkbank && !Daten.ImKurs)
            {
                bank.HelferArbeitet(this, 0.5f * T.Geschick(Daten));
                yield return new WaitForSeconds(0.2f);
            }
            Ziel = null;
        }

        IEnumerator AnDerKasse()
        {
            if (traeger.Anzahl > 0) { yield return Abliefern(); yield break; }
            Theke th = null;
            int wenigste = int.MaxValue;
            foreach (var t in Theke.Alle)
            {
                int n = Andere(t.GeldZone);
                if (n < wenigste) { wenigste = n; th = t; }
            }
            if (th == null) { yield return Warten("wartet auf eine Theke"); yield break; }
            Ziel = th.GeldZone;
            Status = "kassiert";
            yield return Gehe(Mitte(th.GeldZone));
            yield return Drehen(th.transform.position - transform.position);
            while (th && th.isActiveAndEnabled && Daten.rolle == Rolle.Kasse && !Daten.ImKurs)
                yield return new WaitForSeconds(0.3f);
            Ziel = null;
        }

        IEnumerator HinterDerTheke()
        {
            if (traeger.Anzahl > 0) { yield return Abliefern(); yield break; }
            Theke th = null;
            foreach (var t in Theke.Alle) if (Andere(t) == 0) { th = t; break; }
            if (th == null) { yield return Kassiere(); yield break; }
            Ziel = th;
            Status = "berät Kunden";
            yield return Gehe(th.VerkaufsPlatz);
            yield return Drehen(Vector3.back);
            while (th && th.isActiveAndEnabled && Daten.rolle == Rolle.Verkauf && !Daten.ImKurs)
            {
                th.VerkaeuferArbeitet(this, 0.25f * T.Geschick(Daten) * T.ThekenFaktor(Daten));
                yield return new WaitForSeconds(0.2f);
            }
            Ziel = null;
        }

        IEnumerator Kassiere() => AnDerKasse();

        // ---------- Kurs ----------

        IEnumerator ImKurs()
        {
            if (traeger.Anzahl > 0) { yield return Abliefern(); yield break; }
            var raum = Schulungsraum.Aktiv;
            var kurs = Kurs.Finde(Daten.kursId);
            if (raum == null || kurs == null) { yield return Warten("wartet auf den Schulungsraum", 2f); yield break; }
            Ziel = raum;
            Status = "im Kurs: " + kurs.name;
            var platz = raum.Platz(T.KursPlatz(Daten));
            yield return Gehe(platz.position);
            yield return Drehen(platz.forward);
            while (Daten.ImKurs && Daten.kursRest > 0f)
            {
                Daten.kursRest -= Time.deltaTime;
                yield return null;
            }
            T.KursFertig(Daten);
            Jubeln();
            Ziel = null;
        }

        static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.white;
    }
}
