
using UnityEngine;

namespace ParkingChaos
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class ParkingSpot : MonoBehaviour
    {
        public enum Occupancy
        {
            Occupied,
            ReservedForNpc,
            AvailableForPlayer,
            OccupiedByPlayer
        }

        public enum ParkingCheck
        {
            Outside,
            CenterCar,
            AlignCar,
            StopCar,
            Ready
        }

        [Header("Parking Information")]
        [SerializeField] private int slotId;
        [SerializeField] private Occupancy occupancy;

        [Header("Parking Tolerance")]
        [SerializeField, Range(0f, 45f)]
        private float angleTolerance = 35f;

        [SerializeField, Min(0f)]
        private float stopSpeed = 0.65f;

        [SerializeField, Range(0.4f, 1f)]
        private float requiredCoverage = 0.70f;

        [SerializeField, Range(0f, 0.5f)]
        private float positionTolerance = 0.15f;

        [SerializeField, Min(0.1f)]
        private float detectionRadius = 2f;

        [Header("Debug")]
        [SerializeField] private bool showDetectionArea = true;

        private BoxCollider2D area;

        public int SlotId => slotId;
        public Occupancy State => occupancy;

        private void Awake()
        {
            area = GetComponent<BoxCollider2D>();
            area.isTrigger = true;
        }

        public void Configure(int id, Occupancy state)
        {
            slotId = id;
            occupancy = state;
        }

        public bool Accepts(PlayerCarController car)
        {
            return Check(car) == ParkingCheck.Ready;
        }

        public ParkingCheck Check(PlayerCarController car)
        {
            if (occupancy != Occupancy.AvailableForPlayer ||
                car == null ||
                car.Hitbox == null)
            {
                return ParkingCheck.Outside;
            }

            if (area == null)
                area = GetComponent<BoxCollider2D>();

            BoxCollider2D carBox = car.Hitbox;

            Vector2 carCenter =
                carBox.transform.TransformPoint(carBox.offset);

            Vector2 spotCenter =
                area.transform.TransformPoint(area.offset);

            // Detectar si el vehículo está cerca.
            if (Vector2.Distance(carCenter, spotCenter) >
                detectionRadius)
            {
                return ParkingCheck.Outside;
            }

            // El centro debe estar dentro del área.
            if (!IsInsideParkingArea(carCenter, 0f))
                return ParkingCheck.CenterCar;

            // Comprobar orientación.
            float angle = Mathf.Abs(
                Mathf.DeltaAngle(
                    transform.eulerAngles.z,
                    car.transform.eulerAngles.z
                )
            );

            float alignmentError =
                Mathf.Min(angle, 180f - angle);

            if (alignmentError > angleTolerance)
                return ParkingCheck.AlignCar;

            // Calcular cobertura aproximada.
            float coverage = CalculateCoverage(carBox);

            if (coverage < requiredCoverage)
                return ParkingCheck.CenterCar;

            // Comprobar velocidad.
            if (car.Speed > stopSpeed)
                return ParkingCheck.StopCar;

            return ParkingCheck.Ready;
        }

        private bool IsInsideParkingArea(
            Vector2 worldPoint,
            float tolerance)
        {
            Vector2 localPoint =
                area.transform.InverseTransformPoint(worldPoint);

            localPoint -= area.offset;

            Vector2 half = area.size * 0.5f;

            half += area.size * tolerance;

            return Mathf.Abs(localPoint.x) <= half.x &&
                   Mathf.Abs(localPoint.y) <= half.y;
        }

        private float CalculateCoverage(BoxCollider2D carBox)
        {
            const int resolution = 10;

            int inside = 0;
            int total = resolution * resolution;

            for (int x = 0; x < resolution; x++)
            {
                for (int y = 0; y < resolution; y++)
                {
                    float u = (x + 0.5f) / resolution;
                    float v = (y + 0.5f) / resolution;

                    Vector2 localPoint = carBox.offset +
                        new Vector2(
                            (u - 0.5f) * carBox.size.x,
                            (v - 0.5f) * carBox.size.y
                        );

                    Vector2 worldPoint =
                        carBox.transform.TransformPoint(localPoint);

                    if (IsInsideParkingArea(
                        worldPoint,
                        positionTolerance))
                    {
                        inside++;
                    }
                }
            }

            return (float)inside / total;
        }

        public void MarkPlayerParked()
        {
            occupancy = Occupancy.OccupiedByPlayer;
        }

        private void OnDrawGizmosSelected()
        {
            if (!showDetectionArea) return;

            BoxCollider2D box =
                GetComponent<BoxCollider2D>();

            if (box == null) return;

            Matrix4x4 previousMatrix = Gizmos.matrix;

            Gizmos.matrix = transform.localToWorldMatrix;

            // Área original.
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireCube(
                box.offset,
                box.size
            );

            // Área con tolerancia.
            Gizmos.color = Color.green;

            Vector2 expandedSize =
                box.size * (1f + positionTolerance * 2f);

            Gizmos.DrawWireCube(
                box.offset,
                expandedSize
            );

            Gizmos.matrix = previousMatrix;
        }
    }
}
