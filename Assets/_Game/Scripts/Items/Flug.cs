using System;
using System.Collections;
using UnityEngine;

namespace ITWerkstatt.Items
{
    /// <summary>Bogenfluege und kleine Effekte fuer Items.</summary>
    public static class Flug
    {
        /// <summary>Fliegt ein Item im Bogen zu einem (mitbewegten) Ziel.</summary>
        public static IEnumerator Fliege(Item item, Func<Vector3> zielPosition, Func<Quaternion> zielRotation,
            float dauer, float bogen, Action fertig)
        {
            var t = item.transform;
            item.Fliegt = true;
            Vector3 start = t.position;
            Quaternion startRot = t.rotation;
            float z = 0f;
            while (z < 1f)
            {
                z = Mathf.Min(1f, z + Time.deltaTime / dauer);
                float e = 1f - (1f - z) * (1f - z);
                Vector3 p = Vector3.LerpUnclamped(start, zielPosition(), e) + Vector3.up * (bogen * 4f * z * (1f - z));
                t.SetPositionAndRotation(p, Quaternion.Slerp(startRot, zielRotation(), e));
                yield return null;
            }
            item.Fliegt = false;
            fertig?.Invoke();
        }

        /// <summary>Kurzes Aufploppen beim Landen.</summary>
        public static IEnumerator Ploppen(Transform t, float staerke = 0.25f, float dauer = 0.18f)
        {
            float z = 0f;
            while (z < 1f)
            {
                z = Mathf.Min(1f, z + Time.deltaTime / dauer);
                float s = 1f + Mathf.Sin(z * Mathf.PI) * staerke;
                t.localScale = new Vector3(s, 2f - s, s);
                yield return null;
            }
            t.localScale = Vector3.one;
        }
    }
}
