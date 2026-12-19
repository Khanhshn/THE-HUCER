using UnityEngine;

public sealed class SprintStamina
{
    public const float Capacity = 8f;
    public float Remaining { get; private set; } = Capacity;
    public float Fraction => Remaining / Capacity;
    public bool Exhausted { get; private set; }
    public float RecoveryDelay => recoveryDelay;
    float recoveryDelay;

    public void Restore(float remaining, bool exhausted, float delay)
    {
        Remaining = Mathf.Clamp(remaining, 0, Capacity);
        Exhausted = exhausted;
        recoveryDelay = Mathf.Clamp(delay, 0, 1);
    }

    public bool CanSprint(bool held) => held && !Exhausted && Remaining > .0001f;

    public void Tick(bool running, bool sprintHeld, float seconds)
    {
        seconds = Mathf.Max(0, seconds);
        if (running)
        {
            Remaining = Mathf.Max(0, Remaining - seconds);
            recoveryDelay = 1f;
            if (Remaining < .0001f) { Remaining = 0; Exhausted = true; }
        }
        else
        {
            float recoveryTime = Mathf.Max(0, seconds - recoveryDelay);
            recoveryDelay = Mathf.Max(0, recoveryDelay - seconds);
            Remaining = Mathf.Min(Capacity, Remaining + recoveryTime * Capacity / 5f);
        }
        // Releasing Shift after exhaustion avoids short bursts while the key stays held.
        if (!sprintHeld && Remaining > .0001f) Exhausted = false;
    }
}
