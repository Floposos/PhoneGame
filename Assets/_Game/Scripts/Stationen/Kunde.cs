using System;
using System.Collections.Generic;
using ITWerkstatt.Items;
using ITWerkstatt.Spieler;
using UnityEngine;

namespace ITWerkstatt.Stationen
{
    /// <summary>Kunde laeuft Wegpunkte ab, wartet an der Theke, nimmt einen PC und geht.</summary>
    public class Kunde : MonoBehaviour, IBeweger
    {
        [SerializeField] Transform haende;
        [SerializeField] Renderer[] koerper;
        [SerializeField] int hoodieMaterialIndex = -1;

        public Vector3 Geschwindigkeit { get; private set; }
        public float MaxTempo => tempo;
        public Item Ware { get; private set; }
        public bool AmZiel => weg.Count == 0;
        public Transform Haende => haende;

        readonly Queue<Vector3> weg = new();
        float tempo = 2.6f;
        Vector3? blickZiel;
        Action ankunft;

        public void Einrichten(float laufTempo, Color hoodie)
        {
            tempo = laufTempo;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", hoodie);
            foreach (var r in koerper)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && (mats[i].name == "P_hoodie" || mats[i].name == "P_hoodie2"))
                        r.SetPropertyBlock(mpb, i);
            }
        }

        public void GeheZu(IEnumerable<Vector3> punkte, Vector3? danachBlick = null, Action beiAnkunft = null)
        {
            weg.Clear();
            foreach (var p in punkte) weg.Enqueue(p);
            blickZiel = danachBlick;
            ankunft = beiAnkunft;
        }

        public void NimmWare(Item item)
        {
            Ware = item;
            StartCoroutine(Flug.Fliege(item, () => haende.position, () => haende.rotation, 0.3f, 0.7f,
                () => item.transform.SetParent(haende, true)));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (weg.Count == 0)
            {
                Geschwindigkeit = Vector3.Lerp(Geschwindigkeit, Vector3.zero, 1f - Mathf.Exp(-12f * dt));
                if (blickZiel.HasValue)
                {
                    var r = blickZiel.Value - transform.position; r.y = 0f;
                    if (r.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(r), 540f * dt);
                }
                return;
            }
            Vector3 ziel = weg.Peek();
            Vector3 d = ziel - transform.position; d.y = 0f;
            float schritt = tempo * dt;
            if (d.magnitude <= schritt)
            {
                transform.position = new Vector3(ziel.x, transform.position.y, ziel.z);
                weg.Dequeue();
                if (weg.Count == 0) { var a = ankunft; ankunft = null; a?.Invoke(); }
                return;
            }
            Vector3 v = d.normalized * tempo;
            transform.position += v * dt;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 720f * dt);
            Geschwindigkeit = v;
        }
    }
}
