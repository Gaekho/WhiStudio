using System;
using UnityEngine;

namespace WhiStudio.Ship
{
    [Serializable]
    public sealed class ShipStats
    {
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(0)] private int currentHealth = 100;
        [SerializeField, Range(0f, 1f)] private float boardingThresholdRatio = 0.3f;

        public int MaxHealth => maxHealth;
        public int CurrentHealth => currentHealth;
        public float HealthRatio => (float)currentHealth / maxHealth;
        public float BoardingThresholdRatio => boardingThresholdRatio;

        internal void Validate()
        {
            maxHealth = Mathf.Max(1, maxHealth);
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
            boardingThresholdRatio = Mathf.Clamp01(boardingThresholdRatio);
        }

        public void TakeDamage(int amount)
        {
            currentHealth -= Mathf.Clamp(amount, 0, currentHealth);
        }

        public void Repair(int amount)
        {
            currentHealth += Mathf.Clamp(amount, 0, maxHealth - currentHealth);
        }
    }
}
