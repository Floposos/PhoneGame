using ITWerkstatt.Lagerung;
using UnityEngine;

namespace ITWerkstatt.UI
{
    /// <summary>Zeigt "VOLL" ueber dem Kopf, wenn der Stapel voll ist.</summary>
    public class VollAnzeige : MonoBehaviour
    {
        [SerializeField] Traeger traeger;
        [SerializeField] Transform kopf;
        [SerializeField] RectTransform schild;
        [SerializeField] CanvasGroup gruppe;
        [SerializeField] Vector3 versatz = new(0f, 0.5f, 0f);

        Camera kamera;

        void Awake() => kamera = Camera.main;

        void LateUpdate()
        {
            bool voll = traeger && traeger.Voll;
            gruppe.alpha = Mathf.MoveTowards(gruppe.alpha, voll ? 1f : 0f, Time.deltaTime * 8f);
            if (gruppe.alpha <= 0f || !kamera) return;
            schild.position = kamera.WorldToScreenPoint(kopf.position + versatz);
            schild.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 8f) * 0.04f);
        }
    }
}
