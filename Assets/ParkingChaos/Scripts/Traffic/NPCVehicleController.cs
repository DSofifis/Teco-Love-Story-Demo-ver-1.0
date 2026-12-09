
using UnityEngine;

namespace ParkingChaos
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class NPCVehicleController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] 
        private float cruisingSpeed = 2f;

        [SerializeField, Min(0.1f)] 
        private float detectionDistance = 1f;

        [SerializeField] private Vector2[] waypoints;
        [SerializeField] private SpriteRenderer carSprite;
        [SerializeField] private Sprite[] directionSprites = new Sprite[8];

        [Header("Collision Audio")]
        [SerializeField] private bool playSoundOnPlayer = true;
        [SerializeField] private bool playSoundOnNPC = false;

        private Rigidbody2D body;
        private Collider2D ownCollider;
        private int nextWaypoint;

        private bool wasBlocked;

        public void Configure(
            Vector2[] route,
            int startingWaypoint,
            float speed,
            SpriteRenderer visual,
            Sprite[] sprites)
        {
            waypoints = route;
            nextWaypoint = startingWaypoint;
            cruisingSpeed = speed;
            carSprite = visual;
            directionSprites = sprites;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            ownCollider = GetComponent<Collider2D>();

            body.bodyType = RigidbodyType2D.Kinematic;
            body.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            body.interpolation =
                RigidbodyInterpolation2D.Interpolate;

            if (waypoints != null && waypoints.Length > 1)
            {
                int nearest = 0;
                float bestDistance = float.PositiveInfinity;

                for (int i = 0; i < waypoints.Length; i++)
                {
                    float distance =
                        (waypoints[i] - body.position).sqrMagnitude;

                    if (distance >= bestDistance) continue;

                    bestDistance = distance;
                    nearest = i;
                }

                nextWaypoint = (nearest + 1) % waypoints.Length;
            }
        }

        private void OnEnable()
        {
            wasBlocked = false;
        }

        private void Update()
        {
            if (carSprite == null ||
                directionSprites == null ||
                directionSprites.Length != 8)
                return;

            float clockwiseAngle =
                (360f - transform.eulerAngles.z) % 360f;

            int index =
                Mathf.RoundToInt(clockwiseAngle / 45f) % 8;

            if (directionSprites[index] != null)
                carSprite.sprite = directionSprites[index];

            carSprite.transform.localRotation =
                Quaternion.Euler(0f, 0f, -transform.eulerAngles.z);
        }

        private void FixedUpdate()
        {
            if (waypoints == null || waypoints.Length < 2)
                return;

            Vector2 delta = waypoints[nextWaypoint] - body.position;

            if (delta.magnitude < 0.12f)
            {
                nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
                delta = waypoints[nextWaypoint] - body.position;
            }

            if (delta.sqrMagnitude < 0.001f) return;

            Vector2 direction = delta.normalized;

            body.MoveRotation(
                Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);

            Vector2 sensor =
                body.position + direction * detectionDistance;

            bool blocked = false;
            bool shouldPlaySound = false;

            foreach (var hit in Physics2D.OverlapCircleAll(sensor, 0.4f))
            {
                if (hit == ownCollider || hit.isTrigger)
                    continue;

                var player =
                    hit.GetComponentInParent<PlayerCarController>();

                var npc =
                    hit.GetComponentInParent<NPCVehicleController>();

                if (npc == this) continue;

                if (player != null)
                {
                    blocked = true;

                    if (playSoundOnPlayer)
                        shouldPlaySound = true;
                }
                else if (npc != null)
                {
                    blocked = true;

                    if (playSoundOnNPC)
                        shouldPlaySound = true;
                }
            }

            if (blocked)
            {
                if (!wasBlocked && shouldPlaySound)
                {
                    if (StressAudio.Instance != null)
                        StressAudio.Instance.PlayCollision();
                }

                wasBlocked = true;
                return;
            }

            wasBlocked = false;

            body.MovePosition(
                Vector2.MoveTowards(
                    body.position,
                    waypoints[nextWaypoint],
                    cruisingSpeed * Time.fixedDeltaTime));
        }
    }
}
