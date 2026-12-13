using ITWerkstatt.Personal;
using UnityEngine;

namespace ITWerkstatt.UI
{
    /// <summary>Sprueche aus dem IT-Alltag fuer die Sprechblasen.</summary>
    public static class Sprueche
    {
        public static readonly string[] Kunde =
        {
            "Ist das Internet da drin?", "Hat der auch Windows 95?", "Mein Neffe sagt, der ist zu langsam.",
            "Brauche ich dafür ein WLAN-Kabel?", "Kann der auch Excel?", "Ich hab nichts gemacht, ehrlich!",
            "Läuft da Solitär drauf?", "Wo ist die Taste fürs Internet?", "Mein Passwort ist Passwort123.",
            "Ist der virenfrei? Mein alter hatte Schnupfen.", "Geht der auch ohne Strom?",
            "Mein Drucker druckt nur Hieroglyphen.", "Haben Sie den auch in Rosa?", "Ich bräuchte den bis gestern.",
            "Muss ich den neu starten?", "Ich zahle bar. In Münzen.", "Ist da die Cloud schon drin?",
            "Der alte hat nur blau geleuchtet.", "Kann ich den bei Problemen anrufen?", "Ist der schneller als mein Handy?",
        };

        static readonly string[] HelferAllgemein =
        {
            "Ticket ist angelegt.", "Schon mal neu gestartet?", "Das ist kein Bug, das ist ein Feature.",
            "Bei mir geht's.", "Wer hat das Kabel gezogen?", "Erst mal Kaffee.",
        };

        static readonly string[] Traeger =
        {
            "Aus den Knien heben!", "Wer hat das alles bestellt?", "Noch eine Runde, dann Kaffee.",
            "Schrott ist Hardware mit Vergangenheit.", "Ich bin doch kein Gabelstapler!",
        };

        static readonly string[] Werkbank =
        {
            "Hat jemand meinen Schraubenzieher gesehen?", "Eine Schraube ist übrig. Passt schon.",
            "Wärmeleitpaste: viel hilft viel!", "Hab's aus- und wieder eingeschaltet.", "Wer hat den RAM falsch rum gesteckt?",
        };

        static readonly string[] Kasse =
        {
            "Nur bar, das Terminal ist abgestürzt.", "Stimmt so!", "Bon? Der Drucker streikt.", "Ka-tsching!",
        };

        static readonly string[] Sammler =
        {
            "Oh, ein USB-Stick! Lieber nicht einstecken.", "Hier liegt noch was!", "Ein Kabel. Wohin gehört das?",
        };

        static readonly string[] Verkauf =
        {
            "Der ist wie neu. Fast.", "Mit Garantie! Bis zur Tür.", "Den hat nur eine Oma sonntags benutzt.",
            "Der läuft und läuft und läuft.",
        };

        static readonly string[] Kurs =
        {
            "ITIL? Ich dachte, das ist ein Käse.", "Gibt's hier Kekse?", "Ich mach mir Notizen. Im Kopf.",
            "Kommt das in der Prüfung dran?",
        };

        public static readonly string[] TechnikerVoll =
        {
            "Mehr passt nicht drauf!", "Ich bin kein Server-Rack!", "Uff. Erst mal abladen.",
        };

        public static readonly string[] TechnikerKauf =
        {
            "Neu! Riecht noch nach Plastik.", "Investition in die Zukunft!", "Das zahlt sich aus. Hoffentlich.",
            "Der Chef wird stolz sein. Ich bin der Chef.",
        };

        public static readonly string[] TechnikerLeer =
        {
            "Läuft.", "Wer hat schon wieder das WLAN-Passwort geändert?", "Montag. Schon wieder.",
            "Ein Ticket nach dem anderen.", "Hätte ich mal Gärtner gelernt.",
        };

        public static string Helfer(HelferDaten d)
        {
            if (d.ImKurs) return Zufall(Kurs);
            if (Random.value < 0.25f) return Zufall(HelferAllgemein);
            return Zufall(d.rolle switch
            {
                Rolle.Werkbank => Werkbank,
                Rolle.Kasse => Kasse,
                Rolle.Sammler => Sammler,
                Rolle.Verkauf => Verkauf,
                _ => Traeger,
            });
        }

        public static string Zufall(string[] liste) => liste[Random.Range(0, liste.Length)];
    }
}
