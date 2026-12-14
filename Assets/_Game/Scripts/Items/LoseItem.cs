using ITWerkstatt.Lagerung;
using UnityEngine;

namespace ITWerkstatt.Items
{
    /// <summary>Schwebt und dreht sich, bis der Spieler daruebergeht und Platz hat.</summary>
    public class LoseItem : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<LoseItem> Alle = new();

        Item item;
        float zeit;

        public ItemTyp Typ => item ? item.Typ : ItemTyp.Schrott;
        public bool Frei => item != null;

        void OnEnable() => Alle.Add(this);
        void OnDisable() => Alle.Remove(this);

        public void Einrichten(Item i) { item = i; zeit = Random.value * 5f; }

        void Update()
        {
            if (!item) return;
            zeit += Time.deltaTime;
            item.transform.localPosition = Vector3.up * (0.25f + Mathf.Sin(zeit * 3f) * 0.08f);
            item.transform.localRotation = Quaternion.Euler(0f, zeit * 90f, 0f);
            float s = Mathf.Min(1f, zeit * 4f);
            item.transform.localScale = Vector3.one * s;
        }

        void OnTriggerStay(Collider c)
        {
            if (!item) return;
            var t = c.GetComponentInParent<Traeger>();
            if (!t || !t.Akzeptiert(item.Typ)) return;
            var i = item;
            item = null;
            i.transform.localScale = Vector3.one;
            t.Aufnehmen(i);
            Destroy(gameObject);
        }
    }
}
