using UnityEngine;

/// <summary>
/// ミノの種類ごとの色
/// </summary>
public static class MinoColor
{
    public static Color Get(MinoType type)
    {
        switch (type)
        {
            case MinoType.I: return new Color(0.2f, 0.85f, 0.95f);
            case MinoType.O: return new Color(0.95f, 0.85f, 0.2f);
            case MinoType.T: return new Color(0.7f, 0.35f, 0.9f);
            case MinoType.S: return new Color(0.35f, 0.85f, 0.35f);
            case MinoType.Z: return new Color(0.9f, 0.3f, 0.3f);
            case MinoType.J: return new Color(0.3f, 0.45f, 0.95f);
            case MinoType.L: return new Color(0.95f, 0.6f, 0.2f);
            default: return Color.gray;
        }
    }
}
