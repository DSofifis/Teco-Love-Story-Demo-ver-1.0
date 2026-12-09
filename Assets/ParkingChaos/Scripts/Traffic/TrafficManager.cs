using UnityEngine;

namespace ParkingChaos
{
    public sealed class TrafficManager : MonoBehaviour
    {
        [SerializeField, Range(0, 12)] private int activeVehicles = 12;
        [SerializeField] private NPCVehicleController[] vehicles;

        public void Configure(NPCVehicleController[] allVehicles, int activeCount)
        {
            vehicles = allVehicles;
            activeVehicles = Mathf.Clamp(activeCount, 0, allVehicles == null ? 0 : allVehicles.Length);
        }

        private void Start()
        {
            if (vehicles == null) return;
            for (int i = 0; i < vehicles.Length; i++)
                if (vehicles[i] != null) vehicles[i].gameObject.SetActive(i < activeVehicles);
        }
    }
}
