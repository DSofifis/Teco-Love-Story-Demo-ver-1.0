using System;
using UnityEngine;

namespace ParkingChaos
{
    public sealed class CountdownTimer : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float duration = 60f;
        public float Duration => duration;
        public float Remaining { get; private set; }
        public bool IsRunning { get; private set; }
        public event Action ReachedZero;

        private void Awake() => ResetTimer();

        public void ResetTimer()
        {
            Remaining = duration;
            IsRunning = false;
        }

        public void StartTimer()
        {
            ResetTimer();
            IsRunning = true;
        }

        public void StopTimer() => IsRunning = false;

        private void Update()
        {
            if (!IsRunning) return;
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            if (Remaining > 0f) return;
            IsRunning = false;
            ReachedZero?.Invoke();
        }
    }
}
