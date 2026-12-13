using UnityEngine;

namespace ITWerkstatt.Spieler
{
    /// <summary>Alles, was laeuft und animiert werden soll (Spieler, Kunden, spaeter Helfer).</summary>
    public interface IBeweger
    {
        Vector3 Geschwindigkeit { get; }
        float MaxTempo { get; }
    }
}
