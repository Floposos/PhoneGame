using System.Collections.Generic;
using ITWerkstatt.Kern;
using ITWerkstatt.Lagerung;
using ITWerkstatt.Skills;
using UnityEngine;

namespace ITWerkstatt.Items
{
    /// <summary>Legt ab und zu einzelne Schrottteile irgendwo im Gelaende ab, die man im Vorbeilaufen einsammelt.</summary>
    public class BonusSpawner : MonoBehaviour
    {
        [SerializeField] ItemTyp typ = ItemTyp.Schrott;
        [Tooltip("Rechtecke (BoxCollider ohne Kollision, nur als Flaeche), in denen Bonus erscheinen darf")]
        [SerializeField] BoxCollider[] flaechen;
        [SerializeField] LayerMask hindernisse = ~0;

        readonly List<GameObject> aktiv = new();
        float timer = 3f;

        void Update()
        {
            aktiv.RemoveAll(g => g == null);
            timer -= Time.deltaTime;
            if (timer > 0f || aktiv.Count >= Spiel.I.Werte.maxBonus + Mathf.RoundToInt(Spiel.Wert(SkillEffekt.BonusMenge)) || flaechen.Length == 0) return;
            timer = Spiel.I.Werte.bonusIntervall / (1f + Spiel.Wert(SkillEffekt.BonusIntervall));
            for (int versuch = 0; versuch < 10; versuch++)
            {
                var f = flaechen[Random.Range(0, flaechen.Length)];
                var b = f.bounds;
                var p = new Vector3(Random.Range(b.min.x, b.max.x), 0f, Random.Range(b.min.z, b.max.z));
                if (Frei(p)) { Erzeuge(p); return; }
            }
        }

        bool Frei(Vector3 p)
        {
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.6f, 0.55f, hindernisse, QueryTriggerInteraction.Ignore))
                if (c.name != "Boden") return false;
            return true;
        }

        void Erzeuge(Vector3 p)
        {
            var huelle = new GameObject("Bonus_" + typ);
            huelle.transform.position = p;
            var col = huelle.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 0.6f + Spiel.Wert(SkillEffekt.SammelRadius); col.center = Vector3.up * 0.4f;
            var rb = huelle.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
            var item = Spiel.I.Katalog.Erzeuge(typ, p, Quaternion.identity);
            item.transform.SetParent(huelle.transform, true);
            huelle.AddComponent<LoseItem>().Einrichten(item);
            aktiv.Add(huelle);
        }
    }
}
