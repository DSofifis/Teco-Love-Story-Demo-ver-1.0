
using UnityEngine;
using UnityEngine.InputSystem;

namespace ParkingChaos
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class PlayerCarController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float maximumSpeed = 5.5f;
        [SerializeField, Min(0.1f)] private float reverseSpeed = 3.2f;
        [SerializeField, Min(0.1f)] private float acceleration = 28f;
        [SerializeField, Min(0.1f)] private float braking = 36f;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer carSprite;
        [SerializeField] private Sprite[] directionSprites = new Sprite[8];

        [Header("Audio")]
        [SerializeField] private AudioClip hornClip;
        [SerializeField, Range(0f, 1f)] private float hornVolume = 0.55f;

        [Header("Collision")]
        [SerializeField, Min(0f)] private float minimumImpactSpeed = 0.15f;

        private Rigidbody2D body;
        private BoxCollider2D hitbox;
        private AudioSource hornSource;

        private bool driving;
        private float throttle;
        private float currentSpeed;
        private int pendingTurns;

        public float Speed =>
            body == null ? 0f : body.linearVelocity.magnitude;

        public BoxCollider2D Hitbox => hitbox;

        public void ConfigureVisuals(
            SpriteRenderer visual,
            Sprite[] sprites,
            AudioClip horn)
        {
            carSprite = visual;
            directionSprites = sprites;
            hornClip = horn;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<BoxCollider2D>();

            body.gravityScale = 0f;
            body.linearDamping = 0f;
            body.angularDamping = 0f;

            body.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            body.interpolation =
                RigidbodyInterpolation2D.Interpolate;

            body.constraints =
                RigidbodyConstraints2D.FreezeRotation;

            body.rotation =
                Mathf.Round(body.rotation / 90f) * 90f;

            hornSource = gameObject.AddComponent<AudioSource>();
            hornSource.playOnAwake = false;
            hornSource.loop = false;
            hornSource.spatialBlend = 0f;
        }

        public void SetDriving(bool enabled)
        {
            driving = enabled;

            if (!enabled)
            {
                throttle = 0f;
                currentSpeed = 0f;
                pendingTurns = 0;

                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
        }

        private void Update()
        {
            ReadInput();
            UpdateVisuals();
        }

        private void ReadInput()
        {
            throttle = 0f;

            if (!driving || Keyboard.current == null)
                return;

            var keyboard = Keyboard.current;

            bool forward =
                keyboard.wKey.isPressed ||
                keyboard.upArrowKey.isPressed;

            bool reverse =
                keyboard.sKey.isPressed ||
                keyboard.downArrowKey.isPressed;

            throttle =
                (forward ? 1f : 0f) -
                (reverse ? 1f : 0f);

            bool left =
                keyboard.aKey.wasPressedThisFrame ||
                keyboard.leftArrowKey.wasPressedThisFrame;

            bool right =
                keyboard.dKey.wasPressedThisFrame ||
                keyboard.rightArrowKey.wasPressedThisFrame;

            if (left && !right)
                pendingTurns++;

            if (right && !left)
                pendingTurns--;

            if (keyboard.spaceKey.wasPressedThisFrame &&
                hornClip != null)
            {
                hornSource.PlayOneShot(hornClip, hornVolume);
            }
        }

        private void FixedUpdate()
        {
            if (!driving) return;

            HandleTurning();
            HandleMovement();
        }

        private void HandleTurning()
        {
            if (pendingTurns == 0) return;

            body.rotation = Mathf.Repeat(
                body.rotation + pendingTurns * 90f,
                360f
            );

            body.angularVelocity = 0f;
            pendingTurns = 0;
        }

        private void HandleMovement()
        {
            float targetSpeed = throttle >= 0f
                ? throttle * maximumSpeed
                : throttle * reverseSpeed;

            bool changingDirection =
                currentSpeed * targetSpeed < 0f;

            float rate =
                throttle == 0f || changingDirection
                ? braking
                : acceleration;

            currentSpeed = Mathf.MoveTowards(
                currentSpeed,
                targetSpeed,
                rate * Time.fixedDeltaTime
            );

            int directionIndex = Mathf.RoundToInt(
                Mathf.Repeat(body.rotation, 360f) / 90f
            ) % 4;

            Vector2 direction;

            switch (directionIndex)
            {
                case 1:
                    direction = Vector2.left;
                    break;

                case 2:
                    direction = Vector2.down;
                    break;

                case 3:
                    direction = Vector2.right;
                    break;

                default:
                    direction = Vector2.up;
                    break;
            }

            body.linearVelocity =
                direction * currentSpeed;
        }

        private void UpdateVisuals()
        {
            if (carSprite == null ||
                directionSprites == null ||
                directionSprites.Length != 8)
                return;

            float clockwiseAngle =
                Mathf.Repeat(-body.rotation, 360f);

            int index =
                (Mathf.RoundToInt(clockwiseAngle / 90f) * 2) % 8;

            if (directionSprites[index] != null)
                carSprite.sprite = directionSprites[index];

            carSprite.transform.localRotation =
                Quaternion.Euler(
                    0f, 0f, -transform.eulerAngles.z
                );
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!driving) return;

            bool isNPC =
                collision.collider
                    .GetComponentInParent<NPCVehicleController>()
                != null;

            bool isParkedCar =
                collision.collider
                    .GetComponentInParent<ParkedCar>()
                != null;

            if (!isNPC && !isParkedCar)
                return;

            float impactSpeed =
                collision.relativeVelocity.magnitude;

            currentSpeed = 0f;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;

            if (impactSpeed >= minimumImpactSpeed &&
                StressAudio.Instance != null)
            {
                StressAudio.Instance.PlayCollision();
            }
        }
    }
}
