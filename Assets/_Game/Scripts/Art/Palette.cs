using System.Collections.Generic;
using UnityEngine;

namespace ITWerkstatt.Art
{
    /// <summary>
    /// Einzige Quelle aller Farben im Spiel (Art Bible).
    /// Stil: helle, knuffige Werkstatt, runde Formen, kraeftige Farben, warmes Licht.
    /// Materialien werden per Menue "IT-Werkstatt/Materialien aus Palette erzeugen" daraus gebaut.
    /// </summary>
    public static class Palette
    {
        public static readonly IReadOnlyDictionary<string, string> Hex = new Dictionary<string, string>
        {
            // Figur
            { "hoodie",  "#2F80ED" }, { "hoodie2", "#1F5FBF" }, { "skin",  "#F5BE97" },
            { "hair",    "#6B4226" }, { "sole",    "#C9D2E0" },
            // Grundtoene
            { "dark",    "#2E3447" }, { "white",   "#FFFFFF" }, { "metal", "#8E9BB0" },
            // Werkstatt
            { "wood",    "#C98A4B" }, { "wood2",   "#9C6334" }, { "mat",   "#3F8F6B" },
            { "copper",  "#D98B4F" }, { "coffee",  "#5A3A22" },
            // Alter PC
            { "beige",   "#DDD0AC" }, { "beige2",  "#BFB08B" }, { "dust",  "#B9AE96" },
            // Akzente
            { "accent",  "#FFB627" }, { "screen",  "#3BD1A0" }, { "red",   "#EF5B5B" },
            { "note",    "#FFE56B" }, { "note2",   "#FF9EC4" },
            // Umgebung
            { "floor",   "#B9C9DE" }, { "floor2",  "#A6B8D0" }, { "sky",   "#DDE8FF" },
            { "shadow",  "#6B7A8F" },
            // Level
            { "wall",    "#F3E3C7" }, { "wall2",   "#E2CBA6" }, { "asphalt", "#7D8798" },
            { "grass",   "#7CC46B" }, { "plant",   "#4FA36B" },
            { "cash",    "#6CC56B" }, { "cash2",   "#4E9F52" },
        };

        public static Color Get(string key)
        {
            if (Hex.TryGetValue(key, out var hex) && ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            Debug.LogWarning($"Palette: unbekannter Farbschluessel '{key}'");
            return Color.magenta;
        }
    }
}
