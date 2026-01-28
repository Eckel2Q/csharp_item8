using UnityEngine;

[System.Serializable]
public class GooData
{
    public float armor;
    public float salve;
    public float inspire;

    public void Add(GooData other)
    {
        if (other == null) return;
        armor += other.armor;
        salve += other.salve;
        inspire += other.inspire;
        CheckThresholds();
    }

    public GooData SplitHalf()
    {
        GooData half = new GooData
        {
            armor = armor / 2f,
            salve = salve / 2f,
            inspire = inspire / 2f
        };

        armor -= half.armor;
        salve -= half.salve;
        inspire -= half.inspire;

        CheckThresholds(); // Ensure values < 1.0 are cleared
        half.CheckThresholds();

        return half;
    }

    public void CheckThresholds()
    {
        if (armor < 1f) armor = 0f;
        if (salve < 1f) salve = 0f;
        if (inspire < 1f) inspire = 0f;
    }

    public bool HasAny()
    {
        return armor > 0 || salve > 0 || inspire > 0;
    }

    // Visual helper
    public Color GetTintColor()
    {
        float total = armor + salve + inspire;
        if (total < 1f) return new Color(0, 0, 0, 0); // No tint

        // Normalize color channels based on max component to maintain hue intensity
        float maxVal = Mathf.Max(armor, salve, inspire);
        if (maxVal < 0.001f) return new Color(0, 0, 0, 0);

        Color baseColor = new Color(armor / maxVal, salve / maxVal, inspire / maxVal);

        // Calculate opacity
        // Value = 1 --> 10% opacity (0.1)
        // Value >= 20 --> 100% opacity (1.0)
        float alpha = Mathf.Clamp(Mathf.Lerp(0.1f, 1.0f, (total - 1f) / 19f), 0.1f, 1.0f);

        baseColor.a = alpha;
        return baseColor;
    }
}
