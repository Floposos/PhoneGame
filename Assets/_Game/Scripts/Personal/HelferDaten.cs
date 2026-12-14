using System;
using System.Collections.Generic;

namespace ITWerkstatt.Personal
{
    public enum Rolle { Traeger, Werkbank, Kasse, Sammler, Verkauf }
    public enum Werte { Tempo, Tragen, Geschick }

    /// <summary>Alles, was einen Helfer ausmacht und gespeichert wird.</summary>
    [Serializable]
    public class HelferDaten
    {
        public string name;
        public Rolle rolle;
        public int frisur, haarFarbe, hautFarbe, hoodieFarbe, muetzenFarbe;
        public bool brille, muetze;
        public int tempo, tragen, geschick;
        public List<string> kurse = new();
        public string kursId = "";
        public float kursRest;

        public bool ImKurs => !string.IsNullOrEmpty(kursId);

        public int Stufe(Werte w) => w switch { Werte.Tempo => tempo, Werte.Tragen => tragen, _ => geschick };

        public void Erhoehen(Werte w)
        {
            if (w == Werte.Tempo) tempo++;
            else if (w == Werte.Tragen) tragen++;
            else geschick++;
        }
    }

    [Serializable]
    public class TeamStand
    {
        public List<HelferDaten> helfer = new();
    }

    public static class RollenText
    {
        public static string Name(Rolle r) => r switch
        {
            Rolle.Traeger => "Träger",
            Rolle.Werkbank => "Werkbank",
            Rolle.Kasse => "Kasse",
            Rolle.Sammler => "Sammler",
            _ => "Verkauf",
        };

        public static string Beschreibung(Rolle r) => r switch
        {
            Rolle.Traeger => "Schleppt Schrott, Platinen und PCs durch die ganze Kette.",
            Rolle.Werkbank => "Schraubt an einer Werkbank mit, die Bank arbeitet schneller.",
            Rolle.Kasse => "Sammelt das Geld an der Theke ein und rundet gern auf.",
            Rolle.Sammler => "Klaubt verstreute Teile auf, sonst holt er Schrott.",
            _ => "Steht hinter der Theke: Kunden kommen öfter, zahlen schneller, geben Trinkgeld.",
        };

        public static string Wert(Werte w) => w switch { Werte.Tempo => "Tempo", Werte.Tragen => "Tragen", _ => "Geschick" };
    }
}
