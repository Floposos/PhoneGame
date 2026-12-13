using UnityEngine;
using UnityEngine.UI;

namespace ITWerkstatt.UI
{
    /// <summary>
    /// Schild ueber einer Station (Eingang -> Ausgang). Schaut zur Kamera und
    /// wackelt rot, wenn der Spieler die falsche Ware bringt.
    /// </summary>
    public class StationsSchild : MonoBehaviour
    {
        [SerializeField] Image hintergrund;
        [SerializeField] Color normal = new(0.18f, 0.2f, 0.28f, 0.88f);
        [SerializeField] Color warnung = new(0.94f, 0.36f, 0.36f, 0.95f);

        float warnAnteil, wackelZeit;
        Vector3 grundSkala;
        Camera kamera;

        void Awake()
        {
            grundSkala = transform.localScale;
            kamera = Camera.main;
        }

        /// <summary>Jedes Bild aufrufen, solange die falsche Ware anliegt.</summary>
        public void Warnen()
        {
            if (warnAnteil < 0.1f) wackelZeit = 0f;
            warnAnteil = 1f;
        }

        void LateUpdate()
        {
            if (kamera) transform.rotation = Quaternion.LookRotation(transform.position - kamera.transform.position, Vector3.up);
            wackelZeit += Time.deltaTime;
            float wackeln = warnAnteil * Mathf.Sin(wackelZeit * 30f) * Mathf.Exp(-wackelZeit * 3f) * 8f;
            transform.localRotation *= Quaternion.Euler(0f, 0f, wackeln);
            transform.localScale = grundSkala * (1f + warnAnteil * 0.08f);
            if (hintergrund) hintergrund.color = Color.Lerp(normal, warnung, warnAnteil);
            warnAnteil = Mathf.MoveTowards(warnAnteil, 0f, Time.deltaTime * 1.5f);
        }
    }
}
