using System.Collections;
using System.Collections.Generic;
using ITWerkstatt.Kern;
using ITWerkstatt.Personal;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ITWerkstatt.UI
{
    /// <summary>
    /// TEAM-Knopf und Menue: Helfer einstellen, Rollen verteilen, trainieren und zu Kursen schicken.
    /// Wird komplett zur Laufzeit gebaut, im Stil des Skill-Menues.
    /// </summary>
    public class TeamMenue : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset schrift;
        [SerializeField] Sprite kreis, pille;

        static readonly Color Dunkel = new(0.13f, 0.15f, 0.21f, 1f);
        static readonly Color Karte = new(0.2f, 0.23f, 0.31f, 1f);
        static readonly Color Karte2 = new(0.26f, 0.29f, 0.38f, 1f);
        static readonly Color Grau = new(0.36f, 0.39f, 0.47f, 1f);
        static readonly Color Gold = new(1f, 0.71f, 0.15f, 1f);
        static readonly Color Gruen = new(0.3f, 0.75f, 0.45f, 1f);
        static readonly Color Blau = new(0.2f, 0.5f, 0.93f, 1f);
        static readonly Color Lila = new(0.55f, 0.42f, 0.85f, 1f);
        static readonly Color TextLeise = new(1f, 1f, 1f, 0.6f);

        RectTransform knopf, panel, blatt, liste, punkt;
        CanvasGroup panelGruppe;
        TMP_Text plaetzeText, einstellText;
        Image einstellBild;
        readonly HashSet<string> kurseOffen = new();
        readonly List<(HelferDaten d, TMP_Text status, Image balken)> live = new();
        bool neuBauen;
        float takt, bauTakt;

        Team T => Team.I;

        void Start()
        {
            BaueKnopf();
            BauePanel();
            panel.gameObject.SetActive(false);
            if (T) T.Geaendert += () => neuBauen = true;
            Spiel.I.Konto.Geaendert += _ => neuBauen |= panel.gameObject.activeSelf;
            Spiel.I.Erfahrung.Geaendert += _ => neuBauen |= panel.gameObject.activeSelf;
        }

        void Update()
        {
            bool da = T && T.Freigeschaltet;
            if (knopf.gameObject.activeSelf != da) knopf.gameObject.SetActive(da);
            if (!da) return;
            punkt.gameObject.SetActive(T.PlatzFrei && Spiel.I.Konto.Betrag >= T.EinstellKosten);
            if (!panel.gameObject.activeSelf) return;
            takt -= Time.unscaledDeltaTime;
            if (takt > 0f) return;
            takt = 0.25f;
            // Nicht staendig neu bauen (Geld aendert sich dauernd), sonst gehen Taps verloren
            bauTakt -= 0.25f;
            if (neuBauen && bauTakt <= 0f) { neuBauen = false; bauTakt = 0.75f; Liste(); }
            foreach (var (d, status, balken) in live)
            {
                var h = T.HelferVon(d);
                if (status) status.text = d.ImKurs ? $"im Kurs · noch {Mathf.CeilToInt(d.kursRest)} s" : (h ? h.Status : "");
                if (balken)
                {
                    var k = Kurs.Finde(d.kursId);
                    balken.fillAmount = k != null ? 1f - d.kursRest / Mathf.Max(1f, T.KursDauer(k)) : 0f;
                }
            }
        }

        // ---------- Aufbau ----------

        void BaueKnopf()
        {
            knopf = Rect("TeamKnopf", transform);
            knopf.anchorMin = knopf.anchorMax = new Vector2(1f, 0f);
            knopf.pivot = new Vector2(1f, 0f);
            knopf.sizeDelta = new Vector2(190, 190);
            knopf.anchoredPosition = new Vector2(-50, 340);
            var bild = Bild(knopf, kreis, Blau);
            Klickbar(bild, Oeffnen);
            var innen = Rect("Innen", knopf); Fuellen(innen, 10);
            Bild(innen, kreis, Dunkel);
            var t = Text(innen, "TEAM", 44, new Color(0.55f, 0.75f, 1f), TextAlignmentOptions.Center); Fuellen(t.rectTransform, 0);
            punkt = Rect("Hinweis", knopf);
            punkt.anchorMin = punkt.anchorMax = new Vector2(1f, 1f);
            punkt.sizeDelta = new Vector2(56, 56);
            punkt.anchoredPosition = new Vector2(-24, -24);
            Bild(punkt, kreis, new Color(0.94f, 0.36f, 0.36f));
            var pt = Text(punkt, "!", 40, Color.white, TextAlignmentOptions.Center); Fuellen(pt.rectTransform, 0);
            knopf.gameObject.SetActive(false);
        }

        void BauePanel()
        {
            panel = Rect("TeamMenue", transform); Fuellen(panel, 0);
            var dimm = Bild(panel, null, new Color(0.05f, 0.06f, 0.1f, 0.75f));
            dimm.raycastTarget = true;
            panelGruppe = panel.gameObject.AddComponent<CanvasGroup>();

            blatt = Rect("Blatt", panel);
            // Kleiner und mittig, damit rundherum noch etwas vom Spiel zu sehen ist
            blatt.anchorMin = blatt.anchorMax = new Vector2(0.5f, 0.5f);
            blatt.pivot = new Vector2(0.5f, 0.5f);
            blatt.sizeDelta = new Vector2(960f, 1760f);
            blatt.anchoredPosition = new Vector2(0f, 20f);
            Bild(blatt, pille, Dunkel, true);

            var titel = Text(blatt, "TEAM", 76, Color.white, TextAlignmentOptions.MidlineLeft);
            Oben(titel.rectTransform, 50, 30, 400, 100);
            plaetzeText = Text(blatt, "", 40, TextLeise, TextAlignmentOptions.MidlineLeft);
            Oben(plaetzeText.rectTransform, 280, 30, 500, 100);

            var zu = Rect("Zu", blatt); Oben(zu, -1, 30, 100, 100, 40);
            var zb = Bild(zu, kreis, Karte);
            Klickbar(zb, Schliessen);
            var zt = Text(zu, "X", 54, Color.white, TextAlignmentOptions.Center); Fuellen(zt.rectTransform, 0);

            // Liste
            var sicht = Rect("Sicht", blatt);
            sicht.anchorMin = Vector2.zero; sicht.anchorMax = Vector2.one;
            sicht.offsetMin = new Vector2(30, 230); sicht.offsetMax = new Vector2(-30, -150);
            var hit = Bild(sicht, null, new Color(0, 0, 0, 0)); hit.raycastTarget = true;
            sicht.gameObject.AddComponent<RectMask2D>();
            liste = Rect("Liste", sicht);
            liste.anchorMin = new Vector2(0f, 1f); liste.anchorMax = new Vector2(1f, 1f); liste.pivot = new Vector2(0.5f, 1f);
            liste.offsetMin = liste.offsetMax = Vector2.zero;
            var vl = liste.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 24; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            liste.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = sicht.gameObject.AddComponent<ScrollRect>();
            sr.content = liste; sr.horizontal = false; sr.viewport = sicht; sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;

            // Einstellen
            var ek = Rect("Einstellen", blatt);
            ek.anchorMin = new Vector2(0f, 0f); ek.anchorMax = new Vector2(1f, 0f); ek.pivot = new Vector2(0.5f, 0f);
            ek.offsetMin = new Vector2(40, 50); ek.offsetMax = new Vector2(-40, 200);
            einstellBild = Bild(ek, pille, Gruen, true);
            Klickbar(einstellBild, () => { if (T.Einstellen()) StartCoroutine(Ploppen(ek)); });
            einstellText = Text(ek, "", 50, Color.white, TextAlignmentOptions.Center); Fuellen(einstellText.rectTransform, 20);
            einstellText.enableAutoSizing = true; einstellText.fontSizeMin = 30; einstellText.fontSizeMax = 50;
        }

        void Liste()
        {
            live.Clear();
            for (int i = liste.childCount - 1; i >= 0; i--) Destroy(liste.GetChild(i).gameObject);
            plaetzeText.text = $"{T.Daten.Count}/{T.Plaetze} Plätze";

            bool frei = T.PlatzFrei;
            bool genug = Spiel.I.Konto.Betrag >= T.EinstellKosten;
            einstellBild.color = frei && genug ? Gruen : Grau;
            einstellText.text = frei ? $"Helfer einstellen · {Kaufbar_Geld(T.EinstellKosten)}" : "Mehr Plätze über den Team-Ast";

            if (T.Daten.Count == 0)
            {
                var leer = Text(liste, "Noch niemand da. Stell deinen ersten Helfer ein!", 40, TextLeise, TextAlignmentOptions.Center);
                leer.gameObject.AddComponent<LayoutElement>().preferredHeight = 200;
            }
            foreach (var d in T.Daten) Karte_(d);
        }

        void Karte_(HelferDaten d)
        {
            var k = Rect("Karte_" + d.name, liste);
            Bild(k, pille, Karte, true);
            var vl = k.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(30, 30, 26, 30); vl.spacing = 14;
            vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;

            // Kopf: Avatar, Name, Status
            var kopf = Zeile(k, 120);
            var av = Rect("Avatar", kopf); Links(av, 0, 110);
            Bild(av, kreis, Helfer.HoodieFarben[Mathf.Clamp(d.hoodieFarbe, 0, Helfer.HoodieFarben.Length - 1)]);
            var at = Text(av, d.name.Substring(0, 1), 60, Color.white, TextAlignmentOptions.Center); Fuellen(at.rectTransform, 0);
            var name = Text(kopf, d.name, 54, Color.white, TextAlignmentOptions.TopLeft);
            name.rectTransform.anchorMin = new Vector2(0, 0); name.rectTransform.anchorMax = new Vector2(1, 1);
            name.rectTransform.offsetMin = new Vector2(135, 50); name.rectTransform.offsetMax = new Vector2(0, 0);
            var hf = T.HelferVon(d);
            var status = Text(kopf, d.ImKurs ? "im Kurs" : (hf ? hf.Status : ""), 32, TextLeise, TextAlignmentOptions.BottomLeft);
            status.rectTransform.anchorMin = new Vector2(0, 0); status.rectTransform.anchorMax = new Vector2(1, 1);
            status.rectTransform.offsetMin = new Vector2(135, 6); status.rectTransform.offsetMax = new Vector2(0, -70);

            // Rollen
            var rz = Zeile(k, 80);
            var hl = rz.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true;
            foreach (Rolle r in System.Enum.GetValues(typeof(Rolle)))
            {
                var rb = Rect(r.ToString(), rz);
                bool an = d.rolle == r;
                var bb = Bild(rb, pille, an ? Gold : Karte2, true);
                var rolle = r;
                Klickbar(bb, () => T.RolleSetzen(d, rolle));
                var tt = Text(rb, RollenText.Name(r), 30, an ? Dunkel : Color.white, TextAlignmentOptions.Center); Fuellen(tt.rectTransform, 4);
            }
            var rbes = Text(k, RollenText.Beschreibung(d.rolle), 30, TextLeise, TextAlignmentOptions.TopLeft);
            rbes.gameObject.AddComponent<LayoutElement>().preferredHeight = 80;

            // Training
            foreach (Werte w in System.Enum.GetValues(typeof(Werte)))
            {
                var z = Zeile(k, 80);
                int st = d.Stufe(w);
                var wt = Text(z, $"{RollenText.Wert(w)}", 40, Color.white, TextAlignmentOptions.MidlineLeft);
                Links(wt.rectTransform, 0, 260);
                // Stufenpunkte
                var pkt = Rect("Punkte", z); pkt.anchorMin = new Vector2(0, 0.5f); pkt.anchorMax = new Vector2(0, 0.5f);
                pkt.pivot = new Vector2(0, 0.5f); pkt.anchoredPosition = new Vector2(250, 0); pkt.sizeDelta = new Vector2(10 * 34, 30);
                for (int i = 0; i < T.MaxStufe; i++)
                {
                    var p = Rect("P", pkt); p.anchorMin = p.anchorMax = new Vector2(0, 0.5f); p.pivot = new Vector2(0, 0.5f);
                    p.sizeDelta = new Vector2(26, 26); p.anchoredPosition = new Vector2(i * 32, 0);
                    Bild(p, kreis, i < st ? Gold : Karte2);
                }
                var tb = Rect("Trainieren", z);
                tb.anchorMin = new Vector2(1, 0); tb.anchorMax = new Vector2(1, 1); tb.pivot = new Vector2(1, 0.5f);
                tb.sizeDelta = new Vector2(250, -6); tb.anchoredPosition = Vector2.zero;
                bool max = st >= T.MaxStufe;
                int kosten = T.TrainingKosten(d, w);
                bool kann = !max && Spiel.I.Konto.Betrag >= kosten;
                var tbb = Bild(tb, pille, kann ? Gruen : Grau, true);
                var werte = w;
                Klickbar(tbb, () => { if (T.Trainieren(d, werte)) StartCoroutine(Ploppen(tb)); });
                var tbt = Text(tb, max ? "MAX" : "+ " + Kaufbar_Geld(kosten), 36, Color.white, TextAlignmentOptions.Center); Fuellen(tbt.rectTransform, 4);
            }

            // Kurse
            Image balken = null;
            if (d.ImKurs)
            {
                var kz = Zeile(k, 70);
                var bg = Rect("Balken", kz); Fuellen(bg, 0);
                Bild(bg, pille, Karte2, true);
                var fb = Rect("Fuellung", bg); Fuellen(fb, 6);
                balken = Bild(fb, pille, Lila);
                balken.type = Image.Type.Filled; balken.fillMethod = Image.FillMethod.Horizontal;
                var kt = Text(kz, "Weiterbildung: " + Kurs.Finde(d.kursId)?.name, 34, Color.white, TextAlignmentOptions.Center); Fuellen(kt.rectTransform, 6);
            }
            else if (!Team.SchulungsraumDa)
            {
                var hinweis = Text(k, "Kurse gibt es, sobald der Schulungsraum gekauft ist.", 30, TextLeise, TextAlignmentOptions.MidlineLeft);
                hinweis.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;
            }
            else
            {
                bool offen = kurseOffen.Contains(d.name);
                var kz = Zeile(k, 80);
                var kb = Bild(kz, pille, Lila, true);
                Klickbar(kb, () => { if (!kurseOffen.Add(d.name)) kurseOffen.Remove(d.name); Liste(); });
                var kt = Text(kz, $"Weiterbildung ({d.kurse.Count}/{Kurs.Alle.Count})  {(offen ? "-" : "+")}", 36, Color.white, TextAlignmentOptions.Center);
                Fuellen(kt.rectTransform, 6);
                if (offen) foreach (var kurs in Kurs.Alle) KursZeile(k, d, kurs);
            }
            live.Add((d, status, balken));
        }

        void KursZeile(RectTransform k, HelferDaten d, Kurs kurs)
        {
            var z = Zeile(k, 130);
            Bild(z, pille, Karte2, true);
            bool fertig = d.kurse.Contains(kurs.id);
            bool gesperrt = d.kurse.Count < kurs.braucht;
            var n = Text(z, kurs.name, 36, fertig ? Gruen : Color.white, TextAlignmentOptions.TopLeft);
            n.rectTransform.anchorMin = Vector2.zero; n.rectTransform.anchorMax = Vector2.one;
            n.rectTransform.offsetMin = new Vector2(24, 60); n.rectTransform.offsetMax = new Vector2(-290, -12);
            var b = Text(z, Wirkung(kurs) + " · " + kurs.beschreibung, 26, TextLeise, TextAlignmentOptions.TopLeft);
            b.rectTransform.anchorMin = Vector2.zero; b.rectTransform.anchorMax = Vector2.one;
            b.rectTransform.offsetMin = new Vector2(24, 8); b.rectTransform.offsetMax = new Vector2(-290, -62);

            var kn = Rect("Buchen", z);
            kn.anchorMin = new Vector2(1, 0); kn.anchorMax = new Vector2(1, 1); kn.pivot = new Vector2(1, 0.5f);
            kn.sizeDelta = new Vector2(260, -24); kn.anchoredPosition = new Vector2(-12, 0);
            int geld = T.KursGeld(kurs), xp = T.KursXp(kurs);
            bool kann = T.KursMoeglich(d, kurs) && Spiel.I.Konto.Betrag >= geld && Spiel.I.Erfahrung.Betrag >= xp;
            var kb = Bild(kn, pille, fertig ? Gruen : kann ? Lila : Grau, true);
            string text = fertig ? "geschafft" : gesperrt ? $"erst {kurs.braucht} Kurse" : $"{Kaufbar_Geld(geld)}\n{xp} XP · {Mathf.RoundToInt(T.KursDauer(kurs))} s";
            if (!fertig && !gesperrt) Klickbar(kb, () => T.KursStarten(d, kurs));
            var kt = Text(kn, text, 28, Color.white, TextAlignmentOptions.Center); Fuellen(kt.rectTransform, 4);
        }

        static string Wirkung(Kurs k)
        {
            var teile = new List<string>();
            if (k.tempo > 0f) teile.Add($"+{k.tempo * 100f:0} % Tempo");
            if (k.tragen > 0) teile.Add($"+{k.tragen} Tragen");
            if (k.geschick > 0f) teile.Add($"+{k.geschick * 100f:0} % Geschick");
            if (k.theke > 0f) teile.Add($"+{k.theke * 100f:0} % an der Theke");
            return string.Join(", ", teile);
        }

        static string Kaufbar_Geld(long betrag) => "€ " + GeldAnzeige.Format(betrag);

        // ---------- Oeffnen ----------

        void Oeffnen()
        {
            panel.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            panel.SetAsLastSibling();
            Liste();
            liste.anchoredPosition = Vector2.zero;
            takt = 0f;
            StartCoroutine(Einblenden());
        }

        void Schliessen() => panel.gameObject.SetActive(false);

        IEnumerator Einblenden()
        {
            float z = 0f;
            while (z < 1f)
            {
                z = Mathf.Min(1f, z + Time.unscaledDeltaTime / 0.18f);
                float e = 1f - Mathf.Pow(1f - z, 3f);
                panelGruppe.alpha = e;
                blatt.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, e);
                yield return null;
            }
        }

        static IEnumerator Ploppen(Transform t)
        {
            float z = 0f;
            Vector3 b = t.localScale;
            while (z < 1f && t)
            {
                z = Mathf.Min(1f, z + Time.unscaledDeltaTime / 0.25f);
                t.localScale = b * (1f + Mathf.Sin(z * Mathf.PI) * 0.15f);
                yield return null;
            }
            if (t) t.localScale = b;
        }

        // ---------- Bausteine ----------

        static RectTransform Zeile(RectTransform eltern, float hoehe)
        {
            var z = Rect("Zeile", eltern);
            var le = z.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = hoehe; le.minHeight = hoehe;
            return z;
        }

        static void Links(RectTransform r, float x, float b)
        {
            r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 0.5f);
            r.sizeDelta = new Vector2(b, 0); r.anchoredPosition = new Vector2(x, 0);
        }

        static RectTransform Rect(string name, Transform eltern)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(eltern, false);
            return (RectTransform)g.transform;
        }

        static void Fuellen(RectTransform r, float rand)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(rand, rand); r.offsetMax = new Vector2(-rand, -rand);
        }

        static void Oben(RectTransform r, float x, float y, float b, float h, float rechtsAbstand = 0f)
        {
            bool rechts = x < 0f;
            r.anchorMin = r.anchorMax = new Vector2(rechts ? 1f : 0f, 1f);
            r.pivot = new Vector2(rechts ? 1f : 0f, 1f);
            r.sizeDelta = new Vector2(b, h);
            r.anchoredPosition = new Vector2(rechts ? -rechtsAbstand : x, -y);
        }

        Image Bild(RectTransform r, Sprite sp, Color c, bool geteilt = false)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = sp; i.color = c; i.raycastTarget = false;
            if (geteilt) i.type = Image.Type.Sliced;
            return i;
        }

        static Button Klickbar(Image bild, UnityEngine.Events.UnityAction aktion)
        {
            bild.raycastTarget = true;
            var b = bild.gameObject.AddComponent<Button>();
            b.targetGraphic = bild;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(aktion);
            return b;
        }

        TMP_Text Text(Transform eltern, string inhalt, float groesse, Color c, TextAlignmentOptions ausrichtung)
        {
            var r = Rect("Text", eltern);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = schrift; t.text = inhalt; t.fontSize = groesse; t.color = c; t.alignment = ausrichtung;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }
    }
}
