using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITWerkstatt.Skills
{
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
