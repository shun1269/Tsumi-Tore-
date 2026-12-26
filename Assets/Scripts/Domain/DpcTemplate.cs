using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// DPC（TSDを打ってから4ラインパフェを取るテンプレ）で、TSDを打つ直前までに積む形。
/// 参考: https://shiwehi.com/tetris/template/dpc.php （S-01・O-01 くるまDPC、S-05 ライムDPC）
/// </summary>
public class DpcTemplate
{
    // # が積む場所、T がTSDを打つ場所
    public static readonly DpcTemplate Kuruma = new DpcTemplate("くるまDPC", false, new[]
    {
        "-------#--",
        "-------###",
        "#####TTT##",
        "######T###",
        "-###-#####",
    });

    public static readonly DpcTemplate Lime = new DpcTemplate("ライムDPC", false, new[]
    {
        "---##-----",
        "#--##-----",
        "#TTT######",
        "##T#######",
        "######---#",
    });

    public static readonly DpcTemplate MirroredKuruma = Kuruma.Mirror();
    public static readonly DpcTemplate MirroredLime = Lime.Mirror();

    private readonly HashSet<Vector2Int> _stackCells = new HashSet<Vector2Int>();

    public string Name { get; }
    public bool IsMirrored { get; }
    public IReadOnlyCollection<Vector2Int> StackCells => _stackCells;

    private DpcTemplate(string name, bool isMirrored, string[] rows)
    {
        Name = name;
        IsMirrored = isMirrored;

        // rows は上の段から順に並んでいる
        for (int row = 0; row < rows.Length; row++)
        {
            for (int x = 0; x < rows[row].Length; x++)
            {
                if (rows[row][x] == '#')
                {
                    _stackCells.Add(new Vector2Int(x, rows.Length - 1 - row));
                }
            }
        }
    }

    private DpcTemplate(string name, bool isMirrored, IEnumerable<Vector2Int> stackCells)
    {
        Name = name;
        IsMirrored = isMirrored;
        _stackCells.UnionWith(stackCells);
    }

    public bool IsStackCell(Vector2Int position)
    {
        return _stackCells.Contains(position);
    }

    private DpcTemplate Mirror()
    {
        var cells = new List<Vector2Int>();
        foreach (Vector2Int cell in _stackCells)
        {
            cells.Add(new Vector2Int(Field.WIDTH - 1 - cell.x, cell.y));
        }

        return new DpcTemplate(Name, !IsMirrored, cells);
    }
}
