using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITWerkstatt.Skills
{
    public enum SkillAst { Traeger, Werkbank, Team, Handel, Netzwerk }

    /// <summary>Was ein Skill veraendert. "Keiner" heisst: Funktion kommt spaeter, Skill ist noch gesperrt.</summary>
    public enum SkillEffekt
    {
        Keiner, LaufTempo, Kapazitaet, SammelRadius, UebergabeTempo, KapazitaetVerdoppeln, SortenMischen,
        ZerlegenTempo, BauenTempo, BonusTeil, Verkaufspreis, BedienTempo, KundenAndrang, Trinkgeld, AllesTempo,
        SammelTempo, BonusIntervall, BonusMenge, WerkbankLager, ThekenLager, MaxKunden, KundenTempo,
        XpBonus, GeldSegen, BauenDoppelt, MaterialSparen, GeldAutomatik,
        HelferPlaetze, HelferTempo, HelferGeschick, KursRabatt
    }

    [Serializable]
    public class SkillDaten
    {
        public string id;
        public string name;
        [TextArea] public string beschreibung;
        public SkillAst ast;
        public int stufen = 1;
        public SkillEffekt effekt;
        [Tooltip("Wirkung je Stufe, bei Prozent als Anteil (0.05 = 5 %)")]
        public float wertProStufe;
        public int kostenBasis = 5;
        public float kostenFaktor = 1.6f;
        [Tooltip("id des Skills, der vorher gelernt sein muss")]
        public string voraussetzung;
        public int voraussetzungStufe = 1;
        public bool schluessel;
        [Tooltip("Entweder-oder-Partner: wer diesen lernt, kann den anderen nicht mehr lernen")]
        public string ausschluss;
        [Tooltip("Hinweis, wenn der Skill noch nicht verfuegbar ist")]
        public string baldHinweis;

        public bool Verfuegbar => effekt != SkillEffekt.Keiner;
        public int Kosten(int aktuelleStufe) => Mathf.RoundToInt(kostenBasis * Mathf.Pow(kostenFaktor, aktuelleStufe));

        public string WertText(int stufe)
        {
            float w = wertProStufe * stufe;
            return effekt switch
            {
                SkillEffekt.Kapazitaet or SkillEffekt.WerkbankLager or SkillEffekt.ThekenLager => $"+{w:0} Plätze",
                SkillEffekt.BonusMenge => $"+{w:0} Bonus-Teile",
                SkillEffekt.MaxKunden => $"+{w:0} Kunden",
                SkillEffekt.HelferPlaetze => $"+{w:0} Helferplatz",
                SkillEffekt.GeldAutomatik => $"{w:0.#} Bündel/s automatisch",
                SkillEffekt.BonusTeil or SkillEffekt.Trinkgeld or SkillEffekt.GeldSegen or SkillEffekt.BauenDoppelt or SkillEffekt.MaterialSparen => $"{w * 100f:0} % Chance",
                SkillEffekt.SammelRadius => $"+{w:0.0} m",
                SkillEffekt.KapazitaetVerdoppeln => stufe > 0 ? "Stapel x2" : "-",
                SkillEffekt.SortenMischen => stufe > 0 ? "aktiv" : "-",
                SkillEffekt.Keiner => "-",
                _ => $"+{w * 100f:0} %",
            };
        }
    }

    [CreateAssetMenu(menuName = "IT-Werkstatt/Skillbaum")]
    public class SkillBaum : ScriptableObject
    {
        public List<SkillDaten> skills = new();

        public SkillDaten Finde(string id) => skills.Find(s => s.id == id);

        public static string AstName(SkillAst a) => a switch
        {
            SkillAst.Traeger => "Träger",
            SkillAst.Werkbank => "Werkbank",
            SkillAst.Team => "Team",
            SkillAst.Handel => "Handel",
            _ => "Netzwerk",
        };
    }
}
