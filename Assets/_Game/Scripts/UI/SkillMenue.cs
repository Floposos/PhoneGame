using System.Collections;
using System.Collections.Generic;
using ITWerkstatt.Kern;
using ITWerkstatt.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ITWerkstatt.UI
{
    /// <summary>
    /// Skilltree als Vollbild-Menue. Baut sich beim Start komplett aus dem Skillbaum-Asset auf:
    /// Knopf im HUD, fuenf Aeste als Reiter, Knoten mit Verbindungslinien, Detailbereich mit Lernen-Knopf.
    /// </summary>
    public class SkillMenue : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset schrift;
        [SerializeField] Sprite kreis, ring, pille;
        [SerializeField] Color[] astFarben =
        {
            new(0.18f, 0.5f, 0.93f), new(0.85f, 0.55f, 0.25f), new(0.31f, 0.64f, 0.42f),
            new(1f, 0.71f, 0.15f), new(0.55f, 0.45f, 0.9f)
        };

        static readonly Color Dunkel = new(0.13f, 0.15f, 0.21f, 1f);
        static readonly Color Karte = new(0.2f, 0.23f, 0.31f, 1f);
        static readonly Color Grau = new(0.36f, 0.39f, 0.47f, 1f);
        static readonly Color Gold = new(1f, 0.71f, 0.15f, 1f);
        static readonly Color Gruen = new(0.3f, 0.75f, 0.45f, 1f);
        static readonly Color TextHell = new(1f, 1f, 1f, 0.95f);
        static readonly Color TextLeise = new(1f, 1f, 1f, 0.6f);

        class Knoten
        {
            public SkillDaten d;
            public RectTransform rt;
            public Image innen, rand;
            public TMP_Text stufe, name;
        }

        RectTransform panel, inhalt, punkt;
        CanvasGroup panelGruppe;
        TMP_Text xpText, dTitel, dText, dWirkung, dKnopfText;
        Image dKnopfBild;
        Button dKnopf;
        readonly List<Image> tabBilder = new();
        readonly List<Knoten> knoten = new();
        SkillAst ast;
        SkillDaten auswahl;
        float punktTimer;

        SkillSystem S => Spiel.I.Skills;
        Konto Xp => Spiel.I.Erfahrung;

        void Start()
        {
            BaueKnopf();
            BauePanel();
            // Sofort verstecken: auch wenn beim Fuellen etwas schiefgeht, steht das Menue nicht beim Start offen
            panel.gameObject.SetActive(false);
            S.Geaendert += Aktualisieren;
            Xp.Geaendert += _ => Aktualisieren();
            ZeigeAst(SkillAst.Traeger);
        }

        void Update()
        {
            punktTimer -= Time.unscaledDeltaTime;
            if (punktTimer > 0f) return;
            punktTimer = 0.5f;
            punkt.gameObject.SetActive(S.IrgendwasLernbar(Xp.Betrag));
        }

        // ---------- Aufbau ----------

        void BaueKnopf()
        {
            var k = Rect("SkillKnopf", transform);
            k.anchorMin = k.anchorMax = new Vector2(1f, 0f);
            k.pivot = new Vector2(1f, 0f);
            k.sizeDelta = new Vector2(190, 190);
            k.anchoredPosition = new Vector2(-50, 120);
            var bild = Bild(k, kreis, Gold);
            Klickbar(bild, Oeffnen);
            var innen = Rect("Innen", k); Fuellen(innen, 10);
            Bild(innen, kreis, Dunkel);
            var t = Text(innen, "SKILLS", 40, Gold, TextAlignmentOptions.Center); Fuellen(t.rectTransform, 0);
            punkt = Rect("Hinweis", k);
            punkt.anchorMin = punkt.anchorMax = new Vector2(1f, 1f);
            punkt.sizeDelta = new Vector2(56, 56);
            punkt.anchoredPosition = new Vector2(-24, -24);
            Bild(punkt, kreis, new Color(0.94f, 0.36f, 0.36f));
            var pt = Text(punkt, "!", 40, Color.white, TextAlignmentOptions.Center); Fuellen(pt.rectTransform, 0);
        }

        void BauePanel()
        {
            // Abdunkeln (blockiert auch den Joystick)
            panel = Rect("SkillMenue", transform); Fuellen(panel, 0);
            var dimm = Bild(panel, null, new Color(0.05f, 0.06f, 0.1f, 0.75f));
            dimm.raycastTarget = true;
            panelGruppe = panel.gameObject.AddComponent<CanvasGroup>();

            var blatt = Rect("Blatt", panel);
            // Kleiner und mittig, damit rundherum noch etwas vom Spiel zu sehen ist
            blatt.anchorMin = blatt.anchorMax = new Vector2(0.5f, 0.5f);
            blatt.pivot = new Vector2(0.5f, 0.5f);
            blatt.sizeDelta = new Vector2(960f, 1640f);
            blatt.anchoredPosition = new Vector2(0f, 20f);
            Bild(blatt, pille, Dunkel, true);

            // Kopf
            var titel = Text(blatt, "SKILLS", 76, Color.white, TextAlignmentOptions.MidlineLeft);
            Oben(titel.rectTransform, 40, 30, 400, 120);
            var xp = Rect("Xp", blatt); Oben(xp, -1, 40, 300, 100, rechtsAbstand: 170);
            Bild(xp, pille, Karte, true);
            var xi = Rect("Symbol", xp); xi.anchorMin = xi.anchorMax = new Vector2(0f, 0.5f); xi.sizeDelta = new Vector2(76, 76); xi.anchoredPosition = new Vector2(50, 0);
            Bild(xi, kreis, astFarben[4]);
            var xit = Text(xi, "XP", 34, Color.white, TextAlignmentOptions.Center); Fuellen(xit.rectTransform, 0);
            xpText = Text(xp, "0", 52, Color.white, TextAlignmentOptions.MidlineLeft);
            Fuellen(xpText.rectTransform, 0); xpText.rectTransform.offsetMin = new Vector2(100, 0);
            var zu = Rect("Schliessen", blatt); Oben(zu, -1, 35, 110, 110, rechtsAbstand: 35);
            var zb = Bild(zu, kreis, Karte);
            Klickbar(zb, Schliessen);
            var zt = Text(zu, "X", 54, Color.white, TextAlignmentOptions.Center); Fuellen(zt.rectTransform, 0);

            // Reiter
            var reiter = Rect("Reiter", blatt);
            reiter.anchorMin = new Vector2(0, 1); reiter.anchorMax = new Vector2(1, 1); reiter.pivot = new Vector2(0.5f, 1);
            reiter.offsetMin = new Vector2(30, -300); reiter.offsetMax = new Vector2(-30, -175);
            var hl = reiter.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 12; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true; hl.childControlWidth = true; hl.childControlHeight = true;
            for (int i = 0; i < 5; i++)
            {
                var a = (SkillAst)i;
                var tr = Rect("Reiter_" + a, reiter);
                var tb = Bild(tr, pille, Karte, true);
                tabBilder.Add(tb);
                Klickbar(tb, () => ZeigeAst(a));
                var tt = Text(tr, SkillBaum.AstName(a), 34, Color.white, TextAlignmentOptions.Center); Fuellen(tt.rectTransform, 4);
                tt.enableAutoSizing = true; tt.fontSizeMin = 22; tt.fontSizeMax = 34;
            }

            // Baum (scrollbar)
            var sicht = Rect("Ansicht", blatt);
            sicht.anchorMin = Vector2.zero; sicht.anchorMax = Vector2.one;
            sicht.offsetMin = new Vector2(20, 470); sicht.offsetMax = new Vector2(-20, -320);
            sicht.gameObject.AddComponent<RectMask2D>();
            var hit = Bild(sicht, null, new Color(0, 0, 0, 0)); hit.raycastTarget = true;
            inhalt = Rect("Inhalt", sicht);
            inhalt.anchorMin = new Vector2(0, 1); inhalt.anchorMax = new Vector2(1, 1); inhalt.pivot = new Vector2(0.5f, 1);
            var scroll = sicht.gameObject.AddComponent<ScrollRect>();
            scroll.content = inhalt; scroll.horizontal = false; scroll.viewport = sicht; scroll.movementType = ScrollRect.MovementType.Elastic;

            // Details
            var det = Rect("Details", blatt);
            det.anchorMin = new Vector2(0, 0); det.anchorMax = new Vector2(1, 0); det.pivot = new Vector2(0.5f, 0);
            det.offsetMin = new Vector2(30, 30); det.offsetMax = new Vector2(-30, 450);
            Bild(det, pille, Karte, true);
            dTitel = Text(det, "", 54, Color.white, TextAlignmentOptions.TopLeft); Oben(dTitel.rectTransform, 40, 30, 900, 70);
            dTitel.rectTransform.anchorMax = new Vector2(1, 1); dTitel.rectTransform.offsetMax = new Vector2(-40, -30);
            dText = Text(det, "", 38, TextLeise, TextAlignmentOptions.TopLeft); Oben(dText.rectTransform, 40, 105, 900, 110);
            dText.rectTransform.anchorMax = new Vector2(1, 1); dText.rectTransform.offsetMax = new Vector2(-40, -105);
            dWirkung = Text(det, "", 40, Gold, TextAlignmentOptions.TopLeft); Oben(dWirkung.rectTransform, 40, 220, 900, 60);
            dWirkung.rectTransform.anchorMax = new Vector2(1, 1); dWirkung.rectTransform.offsetMax = new Vector2(-40, -220);
            var kn = Rect("Lernen", det);
            kn.anchorMin = new Vector2(0, 0); kn.anchorMax = new Vector2(1, 0); kn.pivot = new Vector2(0.5f, 0);
            kn.offsetMin = new Vector2(40, 30); kn.offsetMax = new Vector2(-40, 150);
            dKnopfBild = Bild(kn, pille, Gruen, true);
            dKnopf = Klickbar(dKnopfBild, Lernen);
            dKnopfText = Text(kn, "", 50, Color.white, TextAlignmentOptions.Center); Fuellen(dKnopfText.rectTransform, 8);
        }

        void ZeigeAst(SkillAst a)
        {
            ast = a;
            for (int i = 0; i < tabBilder.Count; i++) tabBilder[i].color = i == (int)a ? astFarben[i] : Karte;
            foreach (Transform c in inhalt) Destroy(c.gameObject);
            knoten.Clear();

            var liste = S.Baum.skills.FindAll(s => s.ast == a);
            var tiefe = new Dictionary<string, int>();
            int Tiefe(SkillDaten s)
            {
                if (tiefe.TryGetValue(s.id, out var t)) return t;
                var v = string.IsNullOrEmpty(s.voraussetzung) ? null : S.Baum.Finde(s.voraussetzung);
                t = v != null && v.ast == a ? Tiefe(v) + 1 : 0;
                tiefe[s.id] = t;
                return t;
            }
            var reihen = new SortedDictionary<int, List<SkillDaten>>();
            foreach (var s in liste)
            {
                int t = Tiefe(s);
                if (!reihen.TryGetValue(t, out var r)) reihen[t] = r = new List<SkillDaten>();
                r.Add(s);
            }
            const float zeilenAbstand = 300f;
            Canvas.ForceUpdateCanvases();
            float breite = ((RectTransform)inhalt.parent).rect.width;
            var pos = new Dictionary<string, Vector2>();
            int maxTiefe = 0;
            foreach (var kv in reihen)
            {
                maxTiefe = Mathf.Max(maxTiefe, kv.Key);
                var reihe = kv.Value;
                // Kinder unter ihre Eltern sortieren, damit sich Linien moeglichst nicht kreuzen
                if (kv.Key > 0)
                    reihe.Sort((x, y) => ElternX(x).CompareTo(ElternX(y)));
                float abstand = reihe.Count > 1 ? Mathf.Min(300f, (breite - 270f) / (reihe.Count - 1)) : 0f;
                for (int i = 0; i < reihe.Count; i++)
                    pos[reihe[i].id] = new Vector2((i - (reihe.Count - 1) * 0.5f) * abstand, -150f - kv.Key * zeilenAbstand);
            }
            float ElternX(SkillDaten s) => !string.IsNullOrEmpty(s.voraussetzung) && pos.TryGetValue(s.voraussetzung, out var p) ? p.x : 0f;
            inhalt.sizeDelta = new Vector2(0, (maxTiefe + 1) * zeilenAbstand + 120f);
            inhalt.anchoredPosition = Vector2.zero;

            // Linien zuerst, damit sie unter den Knoten liegen
            foreach (var s in liste)
            {
                if (string.IsNullOrEmpty(s.voraussetzung) || !pos.TryGetValue(s.voraussetzung, out var von)) continue;
                var nach = pos[s.id];
                var l = Rect("Linie", inhalt);
                l.anchorMin = l.anchorMax = new Vector2(0.5f, 1f);
                l.pivot = new Vector2(0f, 0.5f);
                l.anchoredPosition = von;
                var d = nach - von;
                l.sizeDelta = new Vector2(d.magnitude, 10f);
                l.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                Bild(l, null, new Color(1f, 1f, 1f, 0.18f));
            }
            foreach (var s in liste) knoten.Add(BaueKnoten(s, pos[s.id]));
            Waehle(liste.Count > 0 ? liste[0] : null);
        }

        Knoten BaueKnoten(SkillDaten s, Vector2 p)
        {
            float g = s.schluessel ? 175f : 145f;
            var rt = Rect("Knoten_" + s.id, inhalt);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(g, g);
            rt.anchoredPosition = p;
            var rand = Bild(rt, kreis, Color.white);
            var innen = Rect("Innen", rt); Fuellen(innen, s.schluessel ? 14 : 10);
            var ib = Bild(innen, kreis, Grau);
            Klickbar(rand, () => Waehle(s));
            var stufe = Text(innen, "", s.schluessel ? 46 : 40, Color.white, TextAlignmentOptions.Center); Fuellen(stufe.rectTransform, 0);
            var name = Text(rt, s.name, 28, TextHell, TextAlignmentOptions.Top);
            var nr = name.rectTransform; nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0f); nr.pivot = new Vector2(0.5f, 1f);
            nr.sizeDelta = new Vector2(235, 80); nr.anchoredPosition = new Vector2(0, -8);
            var k = new Knoten { d = s, rt = rt, innen = ib, rand = rand, stufe = stufe, name = name };
            Faerben(k);
            return k;
        }

        // ---------- Zustand ----------

        void Aktualisieren()
        {
            if (!panel || !panel.gameObject.activeSelf) return;
            foreach (var k in knoten) Faerben(k);
            ZeigeDetails();
        }

        void Faerben(Knoten k)
        {
            var s = k.d;
            int st = S.Stufe(s.id);
            var status = S.Status(s, Xp.Betrag);
            Color farbe = astFarben[(int)s.ast];
            switch (status)
            {
                case SkillStatus.Maximal: k.innen.color = farbe; k.rand.color = Gold; break;
                case SkillStatus.Lernbar: k.innen.color = farbe; k.rand.color = Color.white; break;
                case SkillStatus.ZuWenigXp: k.innen.color = st > 0 ? farbe : Color.Lerp(farbe, Dunkel, 0.55f); k.rand.color = new Color(1, 1, 1, 0.35f); break;
                default: k.innen.color = Grau; k.rand.color = new Color(1, 1, 1, 0.15f); break;
            }
            k.stufe.text = status == SkillStatus.Bald ? "bald" : $"{st}/{s.stufen}";
            k.stufe.fontSize = status == SkillStatus.Bald ? 34 : (s.schluessel ? 46 : 40);
            k.name.color = status is SkillStatus.Bald or SkillStatus.Gesperrt or SkillStatus.Ausgeschlossen ? TextLeise : TextHell;
            k.rt.localScale = Vector3.one * (k.d == auswahl ? 1.12f : 1f);
        }

        void Waehle(SkillDaten s)
        {
            auswahl = s;
            foreach (var k in knoten) Faerben(k);
            ZeigeDetails();
        }

        void ZeigeDetails()
        {
            xpText.text = GeldAnzeige.Format(Xp.Betrag);
            if (auswahl == null) return;
            var s = auswahl;
            int st = S.Stufe(s.id);
            var status = S.Status(s, Xp.Betrag);
            dTitel.text = s.schluessel ? $"{s.name}  <color=#FFB627><size=70%>SCHLÜSSELSKILL</size></color>" : s.name;
            string text = s.beschreibung;
            if (!string.IsNullOrEmpty(s.ausschluss))
            {
                var p = S.Baum.Finde(s.ausschluss);
                if (p != null) text += $" Entweder-oder mit {p.name}.";
            }
            dText.text = text;
            if (!s.Verfuegbar) dWirkung.text = "";
            else if (st >= s.stufen) dWirkung.text = $"Stufe {st}/{s.stufen} · {s.WertText(st)}";
            else if (st == 0) dWirkung.text = $"Stufe 0/{s.stufen} · bringt {s.WertText(1)}";
            else dWirkung.text = $"Stufe {st}/{s.stufen} · {s.WertText(st)}  >  {s.WertText(st + 1)}";

            int kosten = s.Kosten(st);
            dKnopf.interactable = status == SkillStatus.Lernbar;
            dKnopfBild.color = status == SkillStatus.Lernbar ? Gruen : Grau;
            dKnopfText.text = status switch
            {
                SkillStatus.Lernbar => $"LERNEN  ·  {kosten} XP",
                SkillStatus.ZuWenigXp => $"{kosten} XP  ·  noch {kosten - Xp.Betrag} XP",
                SkillStatus.Gesperrt => $"Erst {Name(s.voraussetzung)} Stufe {s.voraussetzungStufe}",
                SkillStatus.Ausgeschlossen => $"Gesperrt durch {Name(s.ausschluss)}",
                SkillStatus.Bald => string.IsNullOrEmpty(s.baldHinweis) ? "Bald verfügbar" : s.baldHinweis,
                _ => "MAXIMAL",
            };
        }

        string Name(string id) => S.Baum.Finde(id)?.name ?? id;

        void Lernen()
        {
            if (auswahl == null || !S.Lernen(auswahl, Xp)) return;
            var k = knoten.Find(x => x.d == auswahl);
            if (k != null) StartCoroutine(Ploppen(k.rt));
        }

        // ---------- Oeffnen / Schliessen ----------

        public void Oeffnen()
        {
            panel.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            panel.SetAsLastSibling();
            ZeigeAst(ast);
            StartCoroutine(Einblenden());
        }

        public void Schliessen() => panel.gameObject.SetActive(false);

        IEnumerator Einblenden()
        {
            float z = 0f;
            var blatt = panel.Find("Blatt");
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
            while (z < 1f)
            {
                z = Mathf.Min(1f, z + Time.unscaledDeltaTime / 0.25f);
                t.localScale = b * (1f + Mathf.Sin(z * Mathf.PI) * 0.25f);
                yield return null;
            }
            t.localScale = b;
        }

        // ---------- Bausteine ----------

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

        /// <summary>Oben links (x>=0) oder oben rechts (x<0, mit rechtsAbstand) verankern.</summary>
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

        TMP_Text Text(Transform eltern, string inhaltText, float groesse, Color c, TextAlignmentOptions ausrichtung)
        {
            var r = Rect("Text", eltern);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = schrift; t.text = inhaltText; t.fontSize = groesse; t.color = c; t.alignment = ausrichtung;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }
    }
}
