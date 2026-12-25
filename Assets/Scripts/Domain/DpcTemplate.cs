using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// DPC（TSDを打ってから4ラインパフェを取るテンプレ）で、TSDを打つまでに組む形。
/// Sを1つ繰り越した状態から始める2パターンを持つ。
/// 参考: https://shiwehi.com/tetris/template/dpc.php （S-01 くるまDPC、S-05 ライムDPC）
/// </summary>
public class DpcTemplate
{
    public static readonly DpcTemplate Kuruma = new DpcTemplate(
        "くるまDPC",
        "-------S--",
        "-------SSI",
        "SLLJJTTTSI",
        "SSLJZZTOOI",
        "-SLJ-ZZOOI");

    public static readonly DpcTemplate Lime = new DpcTemplate(
        "ライムDPC",
        "---OO-----",
        "I--OO-----",
        "ITTTSSZZLL",
        "IJTSSSSZZL",
        "IJJJSS---L");

    public string Name { get; }
    public IReadOnlyDictionary<Vector2Int, MinoType> Cells { get; }

    // rows は上の段から順に書く
    private DpcTemplate(string name, params string[] rows)
    {
        Name = name;

        var cells = new Dictionary<Vector2Int, MinoType>();
        for (int row = 0; row < rows.Length; row++)
        {
            for (int x = 0; x < rows[row].Length; x++)
            {
                MinoType type = ToMinoType(rows[row][x]);
                if (type != MinoType.None)
                {
                    cells.Add(new Vector2Int(x, rows.Length - 1 - row), type);
                }
            }
        }

        Cells = cells;
    }

    private static MinoType ToMinoType(char c)
    {
        switch (c)
        {
            case 'I': return MinoType.I;
            case 'O': return MinoType.O;
            case 'T': return MinoType.T;
            case 'S': return MinoType.S;
            case 'Z': return MinoType.Z;
            case 'J': return MinoType.J;
            case 'L': return MinoType.L;
            default: return MinoType.None;
        }
    }
}
