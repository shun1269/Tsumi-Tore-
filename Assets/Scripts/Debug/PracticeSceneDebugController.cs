using System.Collections.Generic;
using UnityEngine;
using VContainer;

public class PracticeSceneDebugController : MonoBehaviour
{
    private const string ControlsText =
        "← → : 移動\n↓ : ソフトドロップ\nSpace : ハードドロップ\nX / ↑ : 右回転\nZ : 左回転\nC / 左Shift : ホールド\nR : リセット";

    [SerializeField] private GameObject _minoPrefab;
    [SerializeField] private Vector2Int _spawnPosition = new Vector2Int(4, 18);
    [SerializeField] private Vector3 _boardOrigin = new Vector3(-2.25f, -4.5f, 0f);
    [SerializeField] private float _cellSize = 0.5f;
    [SerializeField] private int _visibleRows = Field.HEIGHT;
    [SerializeField] private int _nextCount = 5;

    // ブロックは使い回し、足りないときだけ生成する
    private readonly List<SpriteRenderer> _blocks = new List<SpriteRenderer>();
    private int _usedBlockCount;
    private Field _field;
    private PlaySession _session;

    [Inject]
    public void Construct(Field field, PlaySession session)
    {
        _field = field;
        _session = session;
    }

    private void Start()
    {
        _session.Start(_spawnPosition);
        RefreshVisuals();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            _session.Start(_spawnPosition);
            RefreshVisuals();
            return;
        }

        if (_session.Tick(ReadInput(), Time.deltaTime))
        {
            RefreshVisuals();
        }
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 300, 200), ControlsText);
        if (_session != null && _session.IsGameOver)
        {
            GUI.Label(new Rect(10, 210, 300, 30), "GAME OVER（Rでリセット）");
        }
    }

    private static PlayInput ReadInput()
    {
        return new PlayInput
        {
            LeftPressed = Input.GetKeyDown(KeyCode.LeftArrow),
            LeftHeld = Input.GetKey(KeyCode.LeftArrow),
            RightPressed = Input.GetKeyDown(KeyCode.RightArrow),
            RightHeld = Input.GetKey(KeyCode.RightArrow),
            SoftDropPressed = Input.GetKeyDown(KeyCode.DownArrow),
            SoftDropHeld = Input.GetKey(KeyCode.DownArrow),
            HardDropPressed = Input.GetKeyDown(KeyCode.Space),
            RotateClockwisePressed = Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.UpArrow),
            RotateCounterClockwisePressed = Input.GetKeyDown(KeyCode.Z),
            HoldPressed = Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftShift),
        };
    }

    private void RefreshVisuals()
    {
        if (_minoPrefab == null)
        {
            return;
        }

        _usedBlockCount = 0;

        DrawWalls();
        DrawField();

        Tetrimino current = _session.CurrentMino;
        if (current != null)
        {
            Color ghostColor = GetColor(current.Type);
            ghostColor.a = 0.3f;
            DrawMino(current, _session.GetLandingPosition(), ghostColor, 0);
            DrawMino(current, current.Position, GetColor(current.Type), 1);
        }

        if (_session.HeldMino != null)
        {
            // このターンでホールドを使ったら灰色にする
            Color heldColor = _session.CanHold ? GetColor(_session.HeldMino.Type) : Color.gray;
            DrawPreview(_session.HeldMino, new Vector2Int(-6, _visibleRows - 3), heldColor);
        }

        int nextIndex = 0;
        foreach (Tetrimino next in _session.PeekNext(_nextCount))
        {
            DrawPreview(next, new Vector2Int(Field.WIDTH + 3, _visibleRows - 3 - nextIndex * 3), GetColor(next.Type));
            nextIndex++;
        }

        for (int i = _usedBlockCount; i < _blocks.Count; i++)
        {
            _blocks[i].gameObject.SetActive(false);
        }
    }

    private void DrawWalls()
    {
        Color wallColor = GetColor(MinoType.Wall);
        for (int y = 0; y < _visibleRows; y++)
        {
            DrawBlock(new Vector2Int(-1, y), wallColor, 0);
            DrawBlock(new Vector2Int(Field.WIDTH, y), wallColor, 0);
        }

        // 床は最下段の1つ下に描く
        for (int x = -1; x <= Field.WIDTH; x++)
        {
            DrawBlock(new Vector2Int(x, Field.BOTTOM_VISIBLE_ROW - 1), wallColor, 0);
        }
    }

    private void DrawField()
    {
        for (int y = 0; y < _visibleRows; y++)
        {
            for (int x = 0; x < Field.WIDTH; x++)
            {
                MinoType type = _field.GetCell(x, y);
                if (type != MinoType.None)
                {
                    DrawBlock(new Vector2Int(x, y), GetColor(type), 0);
                }
            }
        }
    }

    private void DrawMino(Tetrimino mino, Vector2Int position, Color color, int sortingOrder)
    {
        foreach (Vector2Int offset in mino.Data.GetOffsets(mino.Rotation))
        {
            Vector2Int cell = position + offset;
            if (cell.y < _visibleRows)
            {
                DrawBlock(cell, color, sortingOrder);
            }
        }
    }

    private void DrawPreview(Tetrimino mino, Vector2Int position, Color color)
    {
        foreach (Vector2Int offset in mino.Data.GetOffsets(RotationState.North))
        {
            DrawBlock(position + offset, color, 0);
        }
    }

    private void DrawBlock(Vector2Int gridPosition, Color color, int sortingOrder)
    {
        if (_usedBlockCount == _blocks.Count)
        {
            GameObject instance = Instantiate(_minoPrefab, transform);
            instance.transform.localScale = Vector3.one * (_cellSize * 0.94f); // マスの境目が見えるよう少し小さくする
            _blocks.Add(instance.GetComponent<SpriteRenderer>());
        }

        SpriteRenderer block = _blocks[_usedBlockCount++];
        block.gameObject.SetActive(true);
        block.transform.position = _boardOrigin + new Vector3(gridPosition.x * _cellSize, gridPosition.y * _cellSize, 0f);
        block.color = color;
        block.sortingOrder = sortingOrder;
    }

    private static Color GetColor(MinoType type)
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
            default: return new Color(0.75f, 0.75f, 0.75f);
        }
    }
}
