using System.Collections.Generic;
using ITWerkstatt.Ausbau;
using ITWerkstatt.Lagerung;
using ITWerkstatt.Personal;
using ITWerkstatt.Stationen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ITWerkstatt.UI
{
    /// <summary>
    /// Sprechblasen ueber Kunden, Helfern und dem Techniker. Ab und zu (alle 10-20 s) sagt jemand etwas,
    /// dazu kurze Kommentare des Technikers bei besonderen Momenten. Nie mehr als zwei Blasen gleichzeitig.
    /// </summary>
    public class Sprechblasen : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset schrift;
        [SerializeField] Sprite pille, kreis;
        [SerializeField] Vector2 abstand = new(10f, 20f);
        [SerializeField] int maxGleichzeitig = 2;
        [SerializeField] float anzeigeDauer = 3.2f;

        static readonly Color Papier = new(1f, 1f, 0.97f, 1f);
        static readonly Color Tinte = new(0.13f, 0.15f, 0.21f, 1f);

        class Blase
        {
            public RectTransform rt, zipfel;
            public CanvasGroup gruppe;
            public TMP_Text text;
            public Transform ziel;
            public float hoehe, zeit;
            public bool aktiv;
        }

        readonly List<Blase> pool = new();
        RectTransform flaeche;
        Camera kamera;
        Traeger spieler;
        float naechste, letzteEreignis = -99f, vollSperre;
        bool warVoll;

        void Start()
        {
            flaeche = (RectTransform)transform;
            naechste = Time.time + Random.Range(6f, 10f);
            foreach (var t in FindObjectsByType<Traeger>(FindObjectsSortMode.None)) if (!t.IstHelfer) spieler = t;
            Kaufbar.Veraendert += BeiKauf;
        }

        void OnDestroy() => Kaufbar.Veraendert -= BeiKauf;

        void BeiKauf(Kaufbar k)
        {
            // Beim Laden des Spielstands werden auch Kaeufe gesetzt, die sollen nicht kommentiert werden
            if (Time.timeSinceLevelLoad < 3f || !k.Gekauft || !spieler) return;
            Ereignis(spieler.transform, Sprueche.Zufall(Sprueche.TechnikerKauf));
        }

        void Update()
        {
            if (!kamera) kamera = Camera.main;
            Techniker();
            if (Time.time >= naechste)
            {
                naechste = Time.time + Random.Range(abstand.x, abstand.y);
                Zufaellig();
            }
            foreach (var b in pool) if (b.aktiv) Bewegen(b);
        }

        void Techniker()
        {
            if (!spieler) return;
            bool voll = spieler.Voll;
            if (voll && !warVoll && Time.time > vollSperre && Random.value < 0.6f)
            {
                vollSperre = Time.time + 40f;
                Ereignis(spieler.transform, Sprueche.Zufall(Sprueche.TechnikerVoll));
            }
            warVoll = voll;
        }

        void Ereignis(Transform wer, string text)
        {
            if (Time.time - letzteEreignis < 4f) return;
            letzteEreignis = Time.time;
            Sagen(wer, text, 2.4f);
        }

        void Zufaellig()
        {
            // Wer redet? Kunden in der Schlange, Helfer, selten der Techniker
            var kandidaten = new List<(Transform t, string s, float h)>();
            foreach (var k in FindObjectsByType<Kunde>(FindObjectsSortMode.None))
                if (k.AmZiel && Sichtbar(k.transform.position)) kandidaten.Add((k.transform, Sprueche.Zufall(Sprueche.Kunde), 2.3f));
            if (Team.I)
                foreach (var h in Team.I.Alle)
                    if (h && Sichtbar(h.transform.position)) kandidaten.Add((h.transform, Sprueche.Helfer(h.Daten), 2.65f));
            if (spieler && (kandidaten.Count == 0 || Random.value < 0.15f))
                kandidaten.Add((spieler.transform, Sprueche.Zufall(Sprueche.TechnikerLeer), 2.4f));
            if (kandidaten.Count == 0) return;
            var w = kandidaten[Random.Range(0, kandidaten.Count)];
            Sagen(w.t, w.s, w.h);
        }

        bool Sichtbar(Vector3 p)
        {
            if (!kamera) return false;
            var v = kamera.WorldToViewportPoint(p);
            return v.z > 0f && v.x > 0.05f && v.x < 0.95f && v.y > 0.1f && v.y < 0.85f;
        }

        public void Sagen(Transform wer, string text, float hoehe)
        {
            if (!wer) return;
            int aktive = 0;
            foreach (var b in pool)
            {
                if (!b.aktiv) continue;
                if (b.ziel == wer) return; // redet schon
                aktive++;
            }
            if (aktive >= maxGleichzeitig) return;
            var blase = Frei();
            blase.ziel = wer;
            blase.hoehe = hoehe;
            blase.zeit = 0f;
            blase.aktiv = true;
            blase.text.text = text;
            var groesse = blase.text.GetPreferredValues(text, 460f, 0f);
            blase.rt.sizeDelta = new Vector2(Mathf.Min(460f, groesse.x) + 56f, groesse.y + 36f);
            blase.rt.gameObject.SetActive(true);
            Bewegen(blase);
        }

        Blase Frei()
        {
            foreach (var b in pool) if (!b.aktiv) return b;
            var neu = Bauen();
            pool.Add(neu);
            return neu;
        }

        void Bewegen(Blase b)
        {
            b.zeit += Time.deltaTime;
            if (!b.ziel || !b.ziel.gameObject.activeInHierarchy || b.zeit > anzeigeDauer + 0.3f || !kamera)
            {
                b.aktiv = false;
                b.rt.gameObject.SetActive(false);
                return;
            }
            Vector3 sp = kamera.WorldToScreenPoint(b.ziel.position + Vector3.up * b.hoehe);
            if (sp.z < 0f) { b.gruppe.alpha = 0f; return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(flaeche, sp, null, out var lokal);
            // Am Bildschirmrand nicht abschneiden; der Zipfel zeigt weiter auf die Figur
            float rand = flaeche.rect.width * 0.5f - b.rt.sizeDelta.x * 0.5f - 20f;
            float x = Mathf.Clamp(lokal.x, -rand, rand);
            b.rt.anchoredPosition = new Vector2(x, lokal.y);
            if (b.zipfel) b.zipfel.anchoredPosition = new Vector2(Mathf.Clamp(lokal.x - x, -b.rt.sizeDelta.x * 0.5f + 30f, b.rt.sizeDelta.x * 0.5f - 30f), 4f);
            // Aufploppen, halten, ausblenden
            float rein = Mathf.Clamp01(b.zeit / 0.22f);
            float s = 1f - Mathf.Pow(1f - rein, 3f) + Mathf.Sin(rein * Mathf.PI) * 0.12f;
            float raus = Mathf.Clamp01((b.zeit - anzeigeDauer) / 0.3f);
            b.rt.localScale = Vector3.one * Mathf.Max(0.01f, s * (1f - raus * 0.2f));
            b.gruppe.alpha = 1f - raus;
        }

        Blase Bauen()
        {
            var g = new GameObject("Blase", typeof(RectTransform));
            var rt = (RectTransform)g.transform;
            rt.SetParent(flaeche, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            var gruppe = g.AddComponent<CanvasGroup>();
            gruppe.blocksRaycasts = false; gruppe.interactable = false;

            // Zipfel nach unten
            var z = new GameObject("Zipfel", typeof(RectTransform));
            var zr = (RectTransform)z.transform;
            zr.SetParent(rt, false);
            zr.anchorMin = zr.anchorMax = new Vector2(0.5f, 0f);
            zr.sizeDelta = new Vector2(30f, 30f);
            zr.anchoredPosition = new Vector2(0f, 4f);
            zr.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var zi = z.AddComponent<Image>(); zi.color = Papier; zi.raycastTarget = false;

            var bild = g.AddComponent<Image>();
            bild.sprite = pille; bild.type = Image.Type.Sliced; bild.color = Papier; bild.raycastTarget = false;

            var t = new GameObject("Text", typeof(RectTransform));
            var tr = (RectTransform)t.transform;
            tr.SetParent(rt, false);
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(28f, 14f); tr.offsetMax = new Vector2(-28f, -18f);
            var text = t.AddComponent<TextMeshProUGUI>();
            text.font = schrift; text.fontSize = 34; text.color = Tinte; text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;

            g.SetActive(false);
            return new Blase { rt = rt, zipfel = zr, gruppe = gruppe, text = text };
        }
    }
}
