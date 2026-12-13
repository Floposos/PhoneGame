using System;

namespace ITWerkstatt.Kern
{
    /// <summary>Geld des Spielers.</summary>
    public class Konto
    {
        public long Betrag { get; private set; }
        public event Action<long> Geaendert;

        public void Einzahlen(long betrag)
        {
            if (betrag <= 0) return;
            Betrag += betrag;
            Geaendert?.Invoke(Betrag);
        }

        public bool Ausgeben(long betrag)
        {
            if (betrag < 0 || Betrag < betrag) return false;
            Betrag -= betrag;
            Geaendert?.Invoke(Betrag);
            return true;
        }
    }
}
