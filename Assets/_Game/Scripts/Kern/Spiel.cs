using ITWerkstatt.Items;
using UnityEngine;

namespace ITWerkstatt.Kern
{
    /// <summary>Zentraler Zugangspunkt fuer Werte, Katalog und Konto. Genau einmal pro Szene.</summary>
    [DefaultExecutionOrder(-1000)]
    public class Spiel : MonoBehaviour
    {
        public static Spiel I { get; private set; }

        [SerializeField] Spielwerte werte;
        [SerializeField] ItemKatalog katalog;

        public Spielwerte Werte => werte;
        public ItemKatalog Katalog => katalog;
        public Konto Konto { get; } = new Konto();

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            katalog.Vorbereiten(transform);
            Application.targetFrameRate = 60;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }
    }
}
