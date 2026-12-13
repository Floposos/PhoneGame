using UnityEngine;

namespace ITWerkstatt.Spieler
{
    /// <summary>
    /// Prozedurale Lauf- und Atemanimation fuer Figuren ohne Rig:
    /// Wippen, Arm- und Beinschwung, Neigung beim Beschleunigen, Gewichtsverlagerung.
    /// </summary>
    public class FigurAnimation : MonoBehaviour
    {
        [Tooltip("Komponente, die IBeweger umsetzt")]
        [SerializeField] MonoBehaviour bewegungsQuelle;
        [SerializeField] Transform armLinks, armRechts, beinLinks, beinRechts;

        [Header("Laufen")]
        [SerializeField] float schrittFrequenz = 2.4f;
        [SerializeField] float wippHoehe = 0.07f;
        [SerializeField] float beinWinkel = 38f;
        [SerializeField] float armWinkel = 42f;
        [SerializeField] float vorneigung = 7f;
        [SerializeField] float gewichtsRoll = 3f;
        [SerializeField] float beschleunigungsNeigung = 0.6f;

        [Header("Stehen")]
        [SerializeField] float atemFrequenz = 0.55f;
        [SerializeField] float atemStaerke = 0.025f;
        [SerializeField] float armRuhe = 4f;

        IBeweger bewegung;
        float phase, tempoAnteil, neigung;
        Vector3 startPos, startSkala, letzteGeschwindigkeit;
        Quaternion startRot, aL, aR, bL, bR;

        void Awake()
        {
            bewegung = bewegungsQuelle as IBeweger;
            startPos = transform.localPosition;
            startRot = transform.localRotation;
            startSkala = transform.localScale;
            aL = armLinks.localRotation; aR = armRechts.localRotation;
            bL = beinLinks.localRotation; bR = beinRechts.localRotation;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 v = bewegung != null ? bewegung.Geschwindigkeit : Vector3.zero;
            float ziel = bewegung != null ? Mathf.Clamp01(v.magnitude / Mathf.Max(0.01f, bewegung.MaxTempo)) : 0f;
            tempoAnteil = Mathf.Lerp(tempoAnteil, ziel, 1f - Mathf.Exp(-12f * dt));

            phase += dt * schrittFrequenz * Mathf.Lerp(0.7f, 1f, tempoAnteil) * Mathf.PI * 2f;
            if (phase > Mathf.PI * 200f) phase -= Mathf.PI * 200f;
            float s = Mathf.Sin(phase);

            // Neigung in Laufrichtung, staerker beim Anlaufen, gedaempft
            float vorwaerts = Vector3.Dot((v - letzteGeschwindigkeit) / dt, transform.parent ? transform.parent.forward : transform.forward);
            letzteGeschwindigkeit = v;
            float neigungsZiel = vorneigung * tempoAnteil + Mathf.Clamp(vorwaerts * beschleunigungsNeigung, -6f, 6f);
            neigung = Mathf.Lerp(neigung, neigungsZiel, 1f - Mathf.Exp(-8f * dt));

            float atem = Mathf.Sin(Time.time * atemFrequenz * Mathf.PI * 2f) * (1f - tempoAnteil);
            float wippen = Mathf.Abs(s) * wippHoehe * tempoAnteil;

            transform.localPosition = startPos + Vector3.up * wippen;
            transform.localRotation = startRot * Quaternion.Euler(neigung, 0f, Mathf.Cos(phase) * gewichtsRoll * tempoAnteil);
            transform.localScale = new Vector3(startSkala.x * (1f - atem * atemStaerke * 0.5f), startSkala.y * (1f + atem * atemStaerke), startSkala.z);

            float bein = s * beinWinkel * tempoAnteil;
            float arm = s * armWinkel * tempoAnteil;
            float ruhe = atem * armRuhe;
            beinLinks.localRotation = Quaternion.AngleAxis(bein, Vector3.right) * bL;
            beinRechts.localRotation = Quaternion.AngleAxis(-bein, Vector3.right) * bR;
            armLinks.localRotation = Quaternion.AngleAxis(-arm, Vector3.right) * Quaternion.AngleAxis(ruhe, Vector3.forward) * aL;
            armRechts.localRotation = Quaternion.AngleAxis(arm, Vector3.right) * Quaternion.AngleAxis(-ruhe, Vector3.forward) * aR;
        }
    }
}
