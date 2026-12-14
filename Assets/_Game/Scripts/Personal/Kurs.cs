using System.Collections.Generic;

namespace ITWerkstatt.Personal
{
    /// <summary>Weiterbildung im Schulungsraum. Dauert etwas, kostet Geld und ein paar XP, wirkt dauerhaft.</summary>
    public class Kurs
    {
        public string id, name, beschreibung;
        public int geld, xp;
        public float dauer;
        public int tragen;
        public float tempo, geschick, theke;
        public int braucht; // so viele andere Kurse vorher

        public static readonly List<Kurs> Alle = new()
        {
            new Kurs { id = "drucker", name = "Erste Hilfe für Drucker", beschreibung = "Papierstau? Kein Problem mehr.", geld = 80, xp = 5, dauer = 20f, tragen = 1, tempo = 0.05f },
            new Kurs { id = "lauftreff", name = "Lauftreff", beschreibung = "Morgens um sechs. Freiwillig.", geld = 120, xp = 10, dauer = 30f, tempo = 0.15f },
            new Kurs { id = "ruecken", name = "Rückenschule", beschreibung = "Aus den Knien heben!", geld = 150, xp = 15, dauer = 40f, tragen = 2 },
            new Kurs { id = "service", name = "Kundenservice-Seminar", beschreibung = "Lächeln, auch wenn es wieder der Drucker ist.", geld = 250, xp = 25, dauer = 50f, theke = 0.4f },
            new Kurs { id = "aplus", name = "CompTIA A+", beschreibung = "Weiß jetzt, wo die RAM-Riegel hingehören.", geld = 300, xp = 30, dauer = 60f, geschick = 0.3f },
            new Kurs { id = "itil", name = "ITIL Foundation", beschreibung = "Alles ist jetzt ein Prozess. Wirklich alles.", geld = 600, xp = 60, dauer = 90f, tempo = 0.1f, geschick = 0.1f, theke = 0.1f, tragen = 1, braucht = 2 },
        };

        public static Kurs Finde(string id) => Alle.Find(k => k.id == id);
    }
}
