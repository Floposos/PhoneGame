using UnityEngine;

namespace ITWerkstatt.Lagerung
{
    /// <summary>Ordentliche Ablage in Reihen und Spalten, Lage fuer Lage nach oben.</summary>
    public class GridLager : Lager
    {
        [SerializeField] int spalten = 2;
        [SerializeField] int reihen = 2;
        [SerializeField] Vector2 abstand = new(0.48f, 0.4f);
        [SerializeField] float lagenHoehe = 0.22f;

        public void SetzeKapazitaet(int wert) => kapazitaet = Mathf.Max(1, wert);

        protected override Vector3 SlotPosition(int index)
        {
            int proLage = Mathf.Max(1, spalten * reihen);
            int lage = index / proLage;
            int rest = index % proLage;
            int s = rest % spalten;
            int r = rest / spalten;
            float x = (s - (spalten - 1) * 0.5f) * abstand.x;
            float z = (r - (reihen - 1) * 0.5f) * abstand.y;
            return new Vector3(x, lage * lagenHoehe, z);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            var a = anker ? anker : transform;
            for (int i = 0; i < Mathf.Min(kapazitaet, spalten * reihen); i++)
                Gizmos.DrawWireCube(a.TransformPoint(SlotPosition(i) + Vector3.up * 0.1f), new Vector3(abstand.x * 0.9f, 0.2f, abstand.y * 0.9f));
        }
    }
}
