using System.Collections.Generic;
using UnityEngine;

namespace ITWerkstatt.Personal
{
    /// <summary>Wird mit dem Kauf aktiv. Helfer im Kurs sitzen auf den Plaetzen.</summary>
    public class Schulungsraum : MonoBehaviour
    {
        public static readonly List<Schulungsraum> Alle = new();
        [SerializeField] Transform[] plaetze;

        public static Schulungsraum Aktiv => Alle.Count > 0 ? Alle[0] : null;
        public int Plaetze => plaetze.Length;
        public Transform Platz(int i) => plaetze[Mathf.Clamp(i, 0, plaetze.Length - 1)];

        void OnEnable() => Alle.Add(this);
        void OnDisable() => Alle.Remove(this);
    }
}
