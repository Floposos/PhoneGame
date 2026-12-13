using System;
using System.Collections.Generic;
using ITWerkstatt.Items;
using UnityEngine;

namespace ITWerkstatt.Lagerung
{
    /// <summary>
    /// Basis fuer alles, was Items haelt: Spielerstapel, Werkbank-Ablagen, Theke.
    /// Unterklassen legen nur fest, wo Platz i liegt.
    /// </summary>
    public abstract class Lager : MonoBehaviour
    {
        [SerializeField] protected Transform anker;
        [SerializeField] protected int kapazitaet = 12;
        [SerializeField] protected float flugDauer = 0.28f;
        [SerializeField] protected float flugBogen = 0.8f;

        protected readonly List<Item> items = new();

        public event Action Geaendert;
        public int Anzahl => items.Count;
        public virtual int Kapazitaet => kapazitaet;
        public bool Voll => items.Count >= Kapazitaet;
        public Transform Anker => anker ? anker : transform;

        protected virtual void Awake()
        {
            if (!anker) anker = transform;
        }

        public virtual bool Akzeptiert(ItemTyp typ) => !Voll;

        public int AnzahlVon(ItemTyp typ)
        {
            int n = 0;
            foreach (var i in items) if (i.Typ == typ && !i.Fliegt) n++;
            return n;
        }

        /// <summary>Item fliegt in dieses Lager.</summary>
        public void Aufnehmen(Item item)
        {
            items.Add(item);
            item.transform.SetParent(null, true);
            StartCoroutine(Flug.Fliege(item,
                () => Anker.TransformPoint(SlotPosition(Index(item))),
                () => Anker.rotation * SlotRotation(Index(item)),
                flugDauer, flugBogen,
                () =>
                {
                    item.transform.SetParent(Anker, true);
                    StartCoroutine(Flug.Ploppen(item.transform));
                    Gelandet(item);
                }));
            Geaendert?.Invoke();
        }

        /// <summary>Oberstes gelandetes Item dieses Typs herausnehmen, oder null.</summary>
        public Item Abgeben(ItemTyp typ)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                if (it.Typ != typ || it.Fliegt) continue;
                items.RemoveAt(i);
                it.transform.SetParent(null, true);
                it.transform.localScale = Vector3.one;
                Geaendert?.Invoke();
                return it;
            }
            return null;
        }

        protected int Index(Item item) => Mathf.Max(0, items.IndexOf(item));
        protected abstract Vector3 SlotPosition(int index);
        protected virtual Quaternion SlotRotation(int index) => Quaternion.identity;
        protected virtual void Gelandet(Item item) { }

        protected virtual void LateUpdate()
        {
            // Nachruecken, wenn darunter etwas entnommen wurde
            float k = 1f - Mathf.Exp(-18f * Time.deltaTime);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.Fliegt || it.transform.parent != Anker) continue;
                it.transform.localPosition = Vector3.Lerp(it.transform.localPosition, SlotPosition(i), k);
                it.transform.localRotation = Quaternion.Slerp(it.transform.localRotation, SlotRotation(i), k);
            }
        }
    }
}
