using UnityEngine;

namespace ITWerkstatt.Stationen
{
    /// <summary>Leuchtet auf und pulsiert leicht, solange der Spieler im Feld steht.</summary>
    public class ZonenMarkierung : MonoBehaviour
    {
        [SerializeField] SpielerZone zone;
        [SerializeField] Renderer flaeche;
        [SerializeField] Color ruhig = new(1f, 1f, 1f, 0.55f);
        [SerializeField] Color aktiv = new(1f, 0.85f, 0.3f, 0.95f);

        MaterialPropertyBlock mpb;
        Vector3 grund;
        float anteil;
        static readonly int Farbe = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            grund = transform.localScale;
        }

        void Update()
        {
            float ziel = zone && zone.Spieler ? 1f : 0f;
            anteil = Mathf.MoveTowards(anteil, ziel, Time.deltaTime * 6f);
            float puls = 1f + anteil * (0.06f + Mathf.Sin(Time.time * 6f) * 0.02f);
            transform.localScale = grund * puls;
            mpb.SetColor(Farbe, Color.Lerp(ruhig, aktiv, anteil));
            flaeche.SetPropertyBlock(mpb);
        }
    }
}
