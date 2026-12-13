using ITWerkstatt.Steuerung;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ITWerkstatt.Spieler
{
    /// <summary>Bewegt die Figur relativ zur Kamera und dreht sie in Laufrichtung.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class SpielerBewegung : MonoBehaviour
    {
        [SerializeField] TouchJoystick joystick;
        [Tooltip("Meter pro Sekunde ohne Skills")]
        [SerializeField] float grundTempo = 4.5f;
        [SerializeField] float beschleunigung = 28f;
        [SerializeField] float drehTempo = 900f;

        /// <summary>Wird spaeter von Skills wie "Sneaker" erhoeht.</summary>
        public float TempoMultiplikator { get; set; } = 1f;
        public float MaxTempo => grundTempo * TempoMultiplikator;
        /// <summary>Tatsaechliche Bodengeschwindigkeit (nach Kollisionen).</summary>
        public Vector3 Geschwindigkeit { get; private set; }

        CharacterController cc;
        Transform kamera;
        float fallTempo;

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

            Vector3 boden = Vector3.MoveTowards(Geschwindigkeit, ziel, beschleunigung * Time.deltaTime);
            if (ziel.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ziel), drehTempo * Time.deltaTime);

            fallTempo = cc.isGrounded ? -2f : fallTempo + Physics.gravity.y * Time.deltaTime;
            cc.Move((boden + Vector3.up * fallTempo) * Time.deltaTime);

            Vector3 echt = cc.velocity;
            Geschwindigkeit = new Vector3(echt.x, 0f, echt.z);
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
