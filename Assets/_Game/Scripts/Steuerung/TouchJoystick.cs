using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace ITWerkstatt.Steuerung
{
    /// <summary>
    /// Schwebender Joystick: erscheint dort, wo der Daumen aufsetzt, und wandert mit,
    /// wenn der Finger weiter als der Radius zieht. Im Editor funktioniert er mit der Maus.
    /// </summary>
    public class TouchJoystick : MonoBehaviour
    {
        [SerializeField] RectTransform basis;
        [SerializeField] RectTransform knopf;
        [SerializeField] CanvasGroup sichtbarkeit;
        [Tooltip("Ausschlag des Knopfes in Canvas-Einheiten")]
        [SerializeField] float radius = 110f;
        [Range(0f, 0.5f)] [SerializeField] float totzone = 0.1f;
        [SerializeField] float einblendTempo = 12f;

        /// <summary>Richtung und Staerke, Laenge 0 bis 1.</summary>
        public Vector2 Richtung { get; private set; }
        public bool Aktiv { get; private set; }

        RectTransform flaeche;
        int fingerIndex = -1;
        bool mausAktiv;
        Vector2 mitte;
        readonly List<RaycastResult> treffer = new();

        void Awake()
        {
            flaeche = (RectTransform)basis.parent;
            sichtbarkeit.alpha = 0f;
        }

        void OnEnable() => EnhancedTouchSupport.Enable();

        void OnDisable() => Loslassen();

        void Update()
        {
            if (!LeseTouch()) LeseMaus();
            float ziel = Aktiv ? 1f : 0f;
            sichtbarkeit.alpha = Mathf.MoveTowards(sichtbarkeit.alpha, ziel, einblendTempo * Time.unscaledDeltaTime);
        }

        bool LeseTouch()
        {
            if (Touchscreen.current == null) return false;
            if (fingerIndex < 0)
            {
                foreach (var t in Touch.activeTouches)
                {
                    if (t.phase != UnityEngine.InputSystem.TouchPhase.Began || UeberUI(t.screenPosition)) continue;
                    fingerIndex = t.finger.index;
                    Beginnen(t.screenPosition);
                    return true;
                }
                return Touch.activeTouches.Count > 0;
            }
            foreach (var t in Touch.activeTouches)
            {
                if (t.finger.index != fingerIndex) continue;
                if (t.phase is UnityEngine.InputSystem.TouchPhase.Ended or UnityEngine.InputSystem.TouchPhase.Canceled) Loslassen();
                else Ziehen(t.screenPosition);
                return true;
            }
            Loslassen();
            return true;
        }

        void LeseMaus()
        {
            var maus = Mouse.current;
            if (maus == null) return;
            Vector2 pos = maus.position.ReadValue();
            if (!mausAktiv && maus.leftButton.wasPressedThisFrame && !UeberUI(pos)) { mausAktiv = true; Beginnen(pos); }
            else if (mausAktiv && maus.leftButton.isPressed) Ziehen(pos);
            else if (mausAktiv) Loslassen();
        }

        void Beginnen(Vector2 bildschirm)
        {
            Aktiv = true;
            mitte = ZuLokal(bildschirm);
            basis.anchoredPosition = mitte;
            knopf.anchoredPosition = Vector2.zero;
            Richtung = Vector2.zero;
        }

        void Ziehen(Vector2 bildschirm)
        {
            Vector2 versatz = ZuLokal(bildschirm) - mitte;
            if (versatz.magnitude > radius)
            {
                // Basis wandert mit, damit der Daumen nie "aus dem Joystick faellt"
                mitte += versatz - versatz.normalized * radius;
                basis.anchoredPosition = mitte;
                versatz = versatz.normalized * radius;
            }
            knopf.anchoredPosition = versatz;
            Vector2 roh = versatz / radius;
            float staerke = Mathf.InverseLerp(totzone, 1f, roh.magnitude);
            Richtung = roh.sqrMagnitude > 0f ? roh.normalized * staerke : Vector2.zero;
        }

        void Loslassen()
        {
            Aktiv = false;
            mausAktiv = false;
            fingerIndex = -1;
            Richtung = Vector2.zero;
            if (knopf) knopf.anchoredPosition = Vector2.zero;
        }

        Vector2 ZuLokal(Vector2 bildschirm)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(flaeche, bildschirm, null, out var lokal);
            return lokal;
        }

        bool UeberUI(Vector2 bildschirm)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            treffer.Clear();
            es.RaycastAll(new PointerEventData(es) { position = bildschirm }, treffer);
            return treffer.Count > 0;
        }
    }
}
