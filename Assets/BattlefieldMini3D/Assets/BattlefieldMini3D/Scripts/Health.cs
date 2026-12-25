using System;
using UnityEngine;

/// <summary>
/// Sistem HP sederhana. Dipakai oleh Player dan Enemy.
/// </summary>
public class Health : MonoBehaviour
{
    public float maxHealth = 100f;

    public float Current { get; private set; }
    public bool IsDead { get { return Current <= 0f; } }

    public event Action<float> OnDamaged; // parameter = jumlah damage
    public event Action OnDeath;

    void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return;

        Current = Mathf.Max(0f, Current - amount);
        if (OnDamaged != null) OnDamaged(amount);

        if (Current <= 0f && OnDeath != null)
        {
            OnDeath();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
    }
}
