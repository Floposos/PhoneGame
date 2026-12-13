using ITWerkstatt.Items;
using ITWerkstatt.Skills;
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
        [SerializeField] SkillBaum skillBaum;

        public Spielwerte Werte => werte;
        public ItemKatalog Katalog => katalog;
        public Konto Konto { get; } = new Konto();
        public Konto Erfahrung { get; } = new Konto();
        public SkillSystem Skills { get; private set; }

        /// <summary>Kurzform fuer Skill-Wirkungen.</summary>
        public static float Wert(SkillEffekt e) => I != null && I.Skills != null ? I.Skills.Wert(e) : 0f;

        /// <summary>Tempo-Faktor aus einem Skill plus "Kaffeemaschine" fuer alles.</summary>
        public static float Tempo(SkillEffekt e) => 1f + Wert(e) + Wert(SkillEffekt.AllesTempo);

        float xpRest;

        /// <summary>XP gutschreiben, inklusive XP-Bonus aus Skills (Bruchteile werden gesammelt).</summary>
        public void XpGeben(int basis)
        {
            xpRest += basis * (1f + Wert(SkillEffekt.XpBonus));
            int ganz = Mathf.FloorToInt(xpRest);
            if (ganz <= 0) return;
            xpRest -= ganz;
            Erfahrung.Einzahlen(ganz);
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            katalog.Vorbereiten(transform);
            Skills = new SkillSystem(skillBaum);
            Skills.Neuberechnen();
            Application.targetFrameRate = 60;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }
    }
}
