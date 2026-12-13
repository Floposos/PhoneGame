using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Skills;
using UnityEngine;

namespace ITWerkstatt.Stationen
{
    /// <summary>Schrotthaufen: Solange der Spieler im Feld steht, fliegt im Takt ein Teil auf den Stapel.</summary>
    public class Quelle : MonoBehaviour
    {
        [SerializeField] SpielerZone zone;
        [SerializeField] ItemTyp typ = ItemTyp.Schrott;
        [SerializeField] Transform austritt;

        float takt;

        void Update()
        {
            var spieler = zone.Spieler;
            if (!spieler) { takt = 0f; return; }
            takt -= Time.deltaTime;
            if (takt > 0f || !spieler.Akzeptiert(typ)) return;
            var p = austritt ? austritt.position : transform.position;
            var item = Spiel.I.Katalog.Erzeuge(typ, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            spieler.Aufnehmen(item);
            takt = Spiel.I.Werte.sammelTakt / (Spiel.Tempo(SkillEffekt.SammelTempo) + Spiel.Wert(SkillEffekt.UebergabeTempo));
        }
    }
}
