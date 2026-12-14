using System.Collections.Generic;
using ITWerkstatt.Lagerung;
using UnityEngine;

namespace ITWerkstatt.Stationen
{
    /// <summary>
    /// Bodenfeld, das erkennt, wer darin steht: der Spieler und Helfer (alle mit Traeger).
    /// Prueft zusaetzlich jedes Bild die Ueberlappung, weil Unity beim Teleportieren
    /// oder Deaktivieren kein OnTriggerExit meldet.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SpielerZone : MonoBehaviour
    {
        readonly Dictionary<Collider, Traeger> drin = new();
        readonly List<Collider> weg = new();
        readonly List<Traeger> alle = new();
        Collider eigener;

        /// <summary>Nur der echte Spieler (fuer Kauffelder und Markierungen).</summary>
        public Traeger Spieler { get; private set; }
        /// <summary>Alle Traeger im Feld, Spieler zuerst.</summary>
        public IReadOnlyList<Traeger> Alle => alle;

        void Awake() => eigener = GetComponent<Collider>();
        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider c)
        {
            var t = c.GetComponentInParent<Traeger>();
            if (!t || drin.ContainsKey(c)) return;
            drin.Add(c, t);
            Neu();
        }

        void OnTriggerExit(Collider c) => Entfernen(c);

        void FixedUpdate()
        {
            if (drin.Count == 0) return;
            weg.Clear();
            foreach (var c in drin.Keys)
                if (!c || !c.enabled || !c.gameObject.activeInHierarchy || !eigener.bounds.Intersects(c.bounds)) weg.Add(c);
            foreach (var c in weg) Entfernen(c);
        }

        void Entfernen(Collider c)
        {
            if (drin.Remove(c)) Neu();
        }

        void Neu()
        {
            alle.Clear();
            Spieler = null;
            foreach (var t in drin.Values)
            {
                if (!t || alle.Contains(t)) continue;
                if (!t.IstHelfer) { Spieler = t; alle.Insert(0, t); }
                else alle.Add(t);
            }
        }

        void OnDisable()
        {
            drin.Clear();
            alle.Clear();
            Spieler = null;
        }
    }
}
