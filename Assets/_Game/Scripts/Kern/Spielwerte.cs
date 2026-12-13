using UnityEngine;

namespace ITWerkstatt.Kern
{
    /// <summary>
    /// Alle Stellschrauben des Spiels an einem Ort. Skills veraendern spaeter nur Multiplikatoren,
    /// die Grundwerte hier bleiben die Ausgangsbasis.
    /// </summary>
    [CreateAssetMenu(menuName = "IT-Werkstatt/Spielwerte")]
    public class Spielwerte : ScriptableObject
    {
        [Header("Tragen")]
        public int traegerKapazitaet = 5;
        [Tooltip("Sekunden zwischen zwei Teilen am Schrotthaufen")]
        public float sammelTakt = 0.15f;
        [Tooltip("Sekunden zwischen zwei Teilen beim Ablegen und Abholen")]
        public float uebergabeTakt = 0.09f;

        [Header("Werkbaenke")]
        public float zerlegenDauer = 1.2f;
        public int bauteileProSchrott = 2;
        public float bauenDauer = 1.6f;
        public int bauteileProPC = 2;
        public int werkbankLager = 12;

        [Header("Verkauf")]
        public int pcPreis = 25;
        public int geldProBuendel = 5;
        public float kundenIntervall = 3f;
        public int maxKunden = 3;
        public float kundenTempo = 2.6f;

        [Header("Neues Spiel")]
        public int startgeld = 30;

        [Header("Erfahrung")]
        public int xpZerlegen = 1;
        public int xpBauen = 2;
        public int xpVerkauf = 3;

        [Header("Bonus-Schrott")]
        public float bonusIntervall = 6f;
        public int maxBonus = 4;
    }
}
