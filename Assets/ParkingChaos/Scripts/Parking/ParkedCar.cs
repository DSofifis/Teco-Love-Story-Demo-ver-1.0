
using UnityEngine;

namespace ParkingChaos
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class ParkedCar : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = false;
        }
    }
}
