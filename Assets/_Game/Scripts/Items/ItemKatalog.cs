using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITWerkstatt.Items
{
    /// <summary>Erzeugt Items aus Prefabs und verwendet freigegebene Items wieder (Pool).</summary>
    [CreateAssetMenu(menuName = "IT-Werkstatt/Item-Katalog")]
    public class ItemKatalog : ScriptableObject
    {
        [Serializable]
        public struct Eintrag
        {
            public ItemTyp typ;
            public Item prefab;
        }

        [SerializeField] Eintrag[] eintraege;

        readonly Dictionary<ItemTyp, Stack<Item>> pool = new();
        Transform poolOrdner;

        public void Vorbereiten(Transform besitzer)
        {
            pool.Clear();
            poolOrdner = new GameObject("ItemPool").transform;
            poolOrdner.SetParent(besitzer, false);
        }

        public Item Erzeuge(ItemTyp typ, Vector3 position, Quaternion rotation)
        {
            Item item;
            if (pool.TryGetValue(typ, out var stapel) && stapel.Count > 0)
            {
                item = stapel.Pop();
                item.transform.SetParent(null, false);
                item.transform.SetPositionAndRotation(position, rotation);
                item.transform.localScale = Vector3.one;
                item.gameObject.SetActive(true);
            }
            else
            {
                item = Instantiate(Prefab(typ), position, rotation);
            }
            item.Fliegt = false;
            return item;
        }

        public void Freigeben(Item item)
        {
            if (item == null) return;
            item.Fliegt = false;
            item.gameObject.SetActive(false);
            item.transform.SetParent(poolOrdner, false);
            if (!pool.TryGetValue(item.Typ, out var stapel)) pool[item.Typ] = stapel = new Stack<Item>();
            stapel.Push(item);
        }

        Item Prefab(ItemTyp typ)
        {
            foreach (var e in eintraege) if (e.typ == typ) return e.prefab;
            throw new ArgumentException($"Kein Prefab fuer {typ} im Item-Katalog");
        }
    }
}
