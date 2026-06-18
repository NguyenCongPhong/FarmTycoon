using UnityEngine;

public enum StatType
{
    MoveSpeed,
    HarvestSpeed,
    SellSpeed,
    ProfitMultiplier
}

[System.Serializable]
public class CharacterBuff
{
    public string buffName;
    public float duration = -1f; // -1 = permanent
    public StatType statType;
    public float multiplier = 1.5f;
    private float timer;

    public virtual void Apply(Character character)
    {
        // Có thể override để thêm effect đặc biệt (VFX, sound...)
    }

    public virtual void Remove(Character character)
    {
        // Cleanup
    }

    public virtual float GetMultiplier(StatType type)
    {
        return type == statType ? multiplier : 1f;
    }

    public void Tick(float deltaTime)
    {
        if (duration > 0)
        {
            timer += deltaTime;
            if (timer >= duration)
            {
                // Buff expired -> sẽ được xử lý ở manager
            }
        }
    }
}