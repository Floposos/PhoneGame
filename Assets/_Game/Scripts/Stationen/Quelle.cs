using System.Collections.Generic;
using ITWerkstatt.Items;
using ITWerkstatt.Kern;
using ITWerkstatt.Lagerung;
using ITWerkstatt.Skills;
using UnityEngine;

namespace ITWerkstatt.Stationen
{
    /// <summary>Schrotthaufen: Wer im Feld steht (Spieler oder Helfer), bekommt im Takt ein Teil auf den Stapel.</summary>
    public class Quelle : MonoBehaviour
    {
        public static readonly List<Quelle> Alle = new();

        [SerializeField] SpielerZone zone;
        [SerializeField] ItemTyp typ = ItemTyp.Schrott;
        [SerializeField] Transform austritt;

        readonly Dictionary<Traeger, float> takte = new();

        public SpielerZone Zone => zone;
        public ItemTyp Typ => typ;

        void OnEnable() => Alle.Add(this);
        void OnDisable() => Alle.Remove(this);

        void Update()
        {
            foreach (var t in zone.Alle)
            {
                takte.TryGetValue(t, out float takt);
                takt -= Time.deltaTime;
                if (takt <= 0f && t.Akzeptiert(typ))
                {
                    var p = austritt ? austritt.position : transform.position;
                    t.Aufnehmen(Spiel.I.Katalog.Erzeuge(typ, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)));
                    takt = Spiel.I.Werte.sammelTakt / (Spiel.Tempo(SkillEffekt.SammelTempo) + Spiel.Wert(SkillEffekt.UebergabeTempo));
                }
                takte[t] = Mathf.Max(takt, 0f);
            }
            if (zone.Alle.Count == 0 && takte.Count > 0) takte.Clear();
        }
    }
}
