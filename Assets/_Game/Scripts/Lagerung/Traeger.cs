using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Skills;
using ITWerkstatt.Spieler;
using UnityEngine;

namespace ITWerkstatt.Lagerung
{
    /// <summary>
    /// Der wackelnde Turm auf dem Ruecken. Nimmt nur eine Warensorte gleichzeitig
    /// (der Skill "Sortiergurt" hebt das spaeter auf).
    /// </summary>
    public class Traeger : Lager
    {
        [SerializeField] MonoBehaviour bewegungsQuelle;
        [Header("Wackeln")]
        [SerializeField] float wackelStaerke = 0.035f;
        [SerializeField] float federHaerte = 60f;
        [SerializeField] float daempfung = 7f;
        [SerializeField] float maxAuslenkung = 0.5f;
        [SerializeField] float turmBiegung = 0.04f;

        public float KapazitaetsBonus { get; set; }
        /// <summary>Helfer haben eigene Werte statt der Spieler-Skills.</summary>
        public bool IstHelfer { get; set; }
        public int HelferKapazitaet { get; set; } = 3;
        /// <summary>Kassierer bringen etwas mehr Geld rein.</summary>
        public float GeldBonus { get; set; }
        public bool SortenMischen { get; set; }
        public override int Kapazitaet
        {
            get
            {
                if (IstHelfer) return HelferKapazitaet;
                if (!Spiel.I) return kapazitaet;
                float k = Spiel.I.Werte.traegerKapazitaet + KapazitaetsBonus + Spiel.Wert(SkillEffekt.Kapazitaet);
                if (Spiel.I.Skills.Aktiv(SkillEffekt.KapazitaetVerdoppeln)) k *= 2f;
                return Mathf.RoundToInt(k);
            }
        }

        IBeweger beweger;
        Vector3 letzteGeschwindigkeit, auslenkung, auslenkTempo;

        protected override void Awake()
        {
            base.Awake();
            beweger = bewegungsQuelle as IBeweger;
        }

        public void SetzeBeweger(IBeweger b) => beweger = b;

        public override bool Akzeptiert(ItemTyp typ)
        {
            if (Voll) return false;
            if (SortenMischen || Spiel.Wert(SkillEffekt.SortenMischen) > 0f || items.Count == 0) return true;
            return items[0].Typ == typ;
        }

        void Update()
        {
            // Feder: Turm schwingt entgegen der Beschleunigung nach
            Vector3 v = beweger != null ? beweger.Geschwindigkeit : Vector3.zero;
            Vector3 a = (v - letzteGeschwindigkeit) / Mathf.Max(Time.deltaTime, 0.0001f);
            letzteGeschwindigkeit = v;
            Vector3 ziel = Vector3.ClampMagnitude(-a * wackelStaerke * 0.1f, maxAuslenkung);
            auslenkTempo += ((ziel - auslenkung) * federHaerte - auslenkTempo * daempfung) * Time.deltaTime;
            auslenkung += auslenkTempo * Time.deltaTime;
            auslenkung = Vector3.ClampMagnitude(auslenkung, maxAuslenkung);
        }

        protected override Vector3 SlotPosition(int index)
        {
            float y = 0f;
            for (int i = 0; i < index && i < items.Count; i++) y += items[i].Hoehe;
            // Je hoeher das Teil, desto weiter schwingt es aus (quadratisch)
            Vector3 lokal = Anker.InverseTransformVector(auslenkung);
            Vector3 seitlich = new Vector3(lokal.x, 0f, lokal.z) * (index * index * turmBiegung);
            return new Vector3(0f, y, 0f) + seitlich;
        }

        protected override Quaternion SlotRotation(int index)
        {
            Vector3 lokal = Anker.InverseTransformVector(auslenkung);
            float anteil = items.Count > 1 ? (float)index / items.Count : 0f;
            return Quaternion.Euler(lokal.z * 25f * anteil, 0f, -lokal.x * 25f * anteil);
        }
    }
}
