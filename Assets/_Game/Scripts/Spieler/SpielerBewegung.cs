using ITWerkstatt.Kern;
using ITWerkstatt.Skills;
using ITWerkstatt.Steuerung;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITWerkstatt.Spieler
{
    /// <summary>Bewegt die Figur relativ zur Kamera und dreht sie in Laufrichtung.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class SpielerBewegung : MonoBehaviour, IBeweger
    {
        [SerializeField] TouchJoystick joystick;
        [Tooltip("Meter pro Sekunde ohne Skills")]
        [SerializeField] float grundTempo = 4.5f;
        [SerializeField] float beschleunigung = 28f;
        [SerializeField] float drehTempo = 900f;

        /// <summary>Wird spaeter von Skills wie "Sneaker" erhoeht.</summary>
        public float TempoMultiplikator { get; set; } = 1f;
        public float MaxTempo => grundTempo * TempoMultiplikator * Spiel.Tempo(SkillEffekt.LaufTempo);
        /// <summary>Tatsaechliche Bodengeschwindigkeit (nach Kollisionen).</summary>
        public Vector3 Geschwindigkeit { get; private set; }

        CharacterController cc;
        Transform kamera;
        float fallTempo;
        Vector3 soll;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (Camera.main) kamera = Camera.main.transform;
        }

        void Update()
        {
            Vector2 eingabe = joystick ? joystick.Richtung : Vector2.zero;
            if (eingabe == Vector2.zero) eingabe = Tastatur();

            Vector3 vor = kamera ? Vector3.ProjectOnPlane(kamera.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 rechts = Vector3.Cross(Vector3.up, vor);
            Vector3 ziel = (rechts * eingabe.x + vor * eingabe.y) * MaxTempo;

            // Eigener Geschwindigkeitszustand (unabhaengig von der Bildrate)
            soll = Vector3.MoveTowards(soll, ziel, beschleunigung * Time.deltaTime);
            if (ziel.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ziel), drehTempo * Time.deltaTime);

            fallTempo = cc.isGrounded ? -2f : Mathf.Max(fallTempo + Physics.gravity.y * Time.deltaTime, -20f);
            Vector3 vorher = transform.position;
            cc.Move((soll + Vector3.up * fallTempo) * Time.deltaTime);

            // Tatsaechliche Bewegung fuer Animation und Stapel (an Waenden = langsamer)
            Vector3 echt = (transform.position - vorher) / Mathf.Max(Time.deltaTime, 0.0001f);
            echt.y = 0f;
            Geschwindigkeit = Vector3.Lerp(Geschwindigkeit, echt, 1f - Mathf.Exp(-20f * Time.deltaTime));
            if (echt.sqrMagnitude < soll.sqrMagnitude * 0.04f) soll = Vector3.MoveTowards(soll, echt, beschleunigung * Time.deltaTime);
        }

        static Vector2 Tastatur()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            var v = new Vector2(
                (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0),
                (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0));
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }
    }
}
