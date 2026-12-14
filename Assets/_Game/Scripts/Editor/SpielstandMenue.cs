using ITWerkstatt.Kern;
using UnityEditor;
using UnityEngine;

namespace ITWerkstatt.EditorTools
{
    public static class SpielstandMenue
    {
        [MenuItem("IT-Werkstatt/Spielstand löschen")]
        static void Loeschen()
        {
            if (Application.isPlaying) { Debug.LogWarning("Erst den Play-Modus beenden."); return; }
            Speicher.Loeschen();
            Debug.Log("Spielstand gelöscht: " + Speicher.Pfad);
        }

        [MenuItem("IT-Werkstatt/Spielstand-Ordner öffnen")]
        static void Oeffnen() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
