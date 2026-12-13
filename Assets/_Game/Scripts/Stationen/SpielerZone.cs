using System.Collections.Generic;
using ITWerkstatt.Lagerung;
using UnityEngine;

namespace ITWerkstatt.Stationen
{
    /// <summary>
    /// Bodenfeld, das erkennt, ob der Spieler darin steht. Prueft zusaetzlich jedes Bild die Ueberlappung,
    /// weil Unity beim Teleportieren oder Deaktivieren kein OnTriggerExit meldet.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SpielerZone : MonoBehaviour
    {
        readonly HashSet<Collider> drin = new();
        readonly List<Collider> weg = new();
        Collider eigener;

        public Traeger Spieler { get; private set; }

        void Awake() => eigener = GetComponent<Collider>();
        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider c)
        {
            var t = c.GetComponentInParent<Traeger>();
            if (!t) return;
            drin.Add(c);
            Spieler = t;
        }

        void OnTriggerExit(Collider c) => Entfernen(c);

        void FixedUpdate()
        {
            if (drin.Count == 0) return;
            weg.Clear();
            foreach (var c in drin)
                if (!c || !c.enabled || !c.gameObject.activeInHierarchy || !eigener.bounds.Intersects(c.bounds)) weg.Add(c);
            foreach (var c in weg) Entfernen(c);
        }

        void Entfernen(Collider c)
        {
            if (!drin.Remove(c)) return;
            if (drin.Count == 0) Spieler = null;
        }

        void OnDisable()
        {
            drin.Clear();
            Spieler = null;
        }
    }
}
