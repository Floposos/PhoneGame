using UnityEngine;

namespace ITWerkstatt.Items
{
    /// <summary>Ein Gegenstand, der getragen, gelagert und verarbeitet werden kann.</summary>
    public class Item : MonoBehaviour
    {
        [SerializeField] ItemTyp typ;
        [Tooltip("Hoehe im Stapel in Metern")]
        [SerializeField] float hoehe = 0.2f;

        public ItemTyp Typ => typ;
        public float Hoehe => hoehe;
        /// <summary>Waehrend einer Flugbewegung steuert der Flug die Position, nicht das Lager.</summary>
        public bool Fliegt { get; set; }
    }
}
