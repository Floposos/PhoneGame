using ITWerkstatt.Kern;
using TMPro;
using UnityEngine;

namespace ITWerkstatt.UI
{
    /// <summary>Zaehlt den Kontostand (Geld oder XP) sichtbar hoch und ploppt bei Einnahmen kurz auf.</summary>
    public class GeldAnzeige : MonoBehaviour
    {
        [SerializeField] bool erfahrung;
        [SerializeField] TMP_Text text;
        [SerializeField] RectTransform puls;

        Konto K => erfahrung ? Spiel.I.Erfahrung : Spiel.I.Konto;
        double angezeigt;
        float plopp;

        void Start()
        {
            K.Geaendert += _ => plopp = 1f;
            angezeigt = K.Betrag;
            Schreiben();
        }

        void Update()
        {
            long ziel = K.Betrag;
            if (System.Math.Abs(ziel - angezeigt) > 0.5)
            {
                angezeigt = System.Math.Abs(ziel - angezeigt) < 1.0 ? ziel : angezeigt + (ziel - angezeigt) * Mathf.Min(1f, Time.deltaTime * 10f);
                Schreiben();
            }
            plopp = Mathf.MoveTowards(plopp, 0f, Time.deltaTime * 5f);
            if (puls) puls.localScale = Vector3.one * (1f + plopp * 0.15f);
        }

        void Schreiben() => text.text = Format((long)System.Math.Round(angezeigt));

        public static string Format(long wert)
        {
            if (wert >= 1_000_000) return (wert / 1_000_000f).ToString("0.##") + " Mio";
            if (wert >= 10_000) return (wert / 1000f).ToString("0.#") + "k";
            return wert.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        }
    }
}
