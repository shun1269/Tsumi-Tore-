using System.Collections.Generic;
using UnityEngine;
using VContainer;

public class PracticeSceneDebugController : MonoBehaviour
{
    private const string ControlsText =
        "← → : 移動\n↓ : ソフトドロップ\nSpace : ハードドロップ\nX / ↑ : 右回転\nZ : 左回転\nC / 左Shift : ホールド\n\n1 : くるまDPC（O→Sの順）\n2 : ライムDPC（S→Oの順）\n3 : ランダム（組み分け練習）\n0 : 自由プレイ\nR : 新しいツモで開始\nT : 同じツモでやり直し\nG : お手本の表示切替";

    [SerializeField] private GameObject _minoPrefab;
    [SerializeField] private Vector2Int _spawnPosition = new Vector2Int(4, 18);
    [SerializeField] private Vector3 _boardOrigin = new Vector3(-2.25f, -4.5f, 0f);
    [SerializeField] private float _cellSize = 0.5f;
    [SerializeField] private int _visibleRows = Field.HEIGHT;
    [SerializeField] private int _nextCount = 5;
    [SerializeField] private GameMode _initialMode = GameMode.Kuruma;

    // ブロックは使い回し、足りないときだけ生成する
    private readonly List<SpriteRenderer> _blocks = new List<SpriteRenderer>();
    private int _usedBlockCount;
    private Field _field;
    private PlaySession _session;
    private PracticeSession _practice;
    private bool _showsGuide;

    [Inject]
    public void Construct(Field field, PlaySession session, PracticeSession practice)
    {
        _practice = practice;
        _field = field;
        _session = session;
    }

    private void Start()
    {
        StartMode(_initialMode);
    }

    private void StartMode(GameMode mode)
    {
        // ランダムは組み分けを自分で判断する練習なので、最初はお手本を隠す
        _showsGuide = mode != GameMode.Random;
        _practice.Start(mode, _spawnPosition);
        RefreshVisuals();
    }

    private void Update()
    {
        if (HandleMenuKeys())
        {
            RefreshVisuals();
            return;
        }

        if (_practice.Tick(ReadInput(), Time.deltaTime))
        {
            RefreshVisuals();
        }
    }

    // モード切替・やり直し・お手本表示のキーを処理する。何か押されたら true を返す。
    private bool HandleMenuKeys()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) StartMode(GameMode.Kuruma);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) StartMode(GameMode.Lime);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) StartMode(GameMode.Random);
        else if (Input.GetKeyDown(KeyCode.Alpha0)) StartMode(GameMode.Free);
        else if (Input.GetKeyDown(KeyCode.R)) _practice.Start(_practice.Mode, _spawnPosition);
        else if (Input.GetKeyDown(KeyCode.T)) _practice.Retry();
        else if (Input.GetKeyDown(KeyCode.G)) _showsGuide = !_showsGuide;
        else return false;

        return true;
    }

    private void OnGUI()
    {
        if (_practice == null)
        {
            return;
        }

        GUI.Label(new Rect(10, 10, 300, 280), ControlsText);
        GUI.Label(new Rect(10, 300, 300, 80), GetStatusText());
    }

    private string GetStatusText()
    {
        switch (_practice.State)
        {
            case GameState.PracticePhase1_BuildTSD:
                string target = _showsGuide ? $"（{_practice.Template.Name}）" : "";
                return $"① TSDを組む{target}\n残り {PracticeSession.TsdMinoLimit - _session.PlacedCount} ミノ";
            case GameState.PracticePhase2_BuildPC:
                return $"② パーフェクトクリアを狙う\n残り {PracticeSession.PerfectClearMinoLimit - _session.PlacedCount} ミノ";
            case GameState.Result_Success:
                return $"成功！\n{_practice.ResultMessage}\nR : 次へ";
            case GameState.Result_Failed:
                return $"失敗（{_practice.Template.Name}）\n{_practice.ResultMessage}\nT : 同じツモでやり直し";
            default:
                return _session.IsGameOver ? "GAME OVER（Rでリセット）" : "自由プレイ";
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
        DrawGuide();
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

    // TSDを組むお手本を、小さい点で盤面の後ろに描く
    private void DrawGuide()
    {
        if (!_showsGuide || _practice.State != GameState.PracticePhase1_BuildTSD)
        {
            return;
        }

        foreach (KeyValuePair<Vector2Int, MinoType> cell in _practice.Template.Cells)
        {
            DrawBlock(cell.Key, GetColor(cell.Value), -1, 0.35f);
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

    // scale の既定値は、マスの境目が見えるよう1より少し小さくしている
    private void DrawBlock(Vector2Int gridPosition, Color color, int sortingOrder, float scale = 0.94f)
    {
        if (_usedBlockCount == _blocks.Count)
        {
            GameObject instance = Instantiate(_minoPrefab, transform);
            _blocks.Add(instance.GetComponent<SpriteRenderer>());
        }

        SpriteRenderer block = _blocks[_usedBlockCount++];
        block.gameObject.SetActive(true);
        block.transform.position = _boardOrigin + new Vector3(gridPosition.x * _cellSize, gridPosition.y * _cellSize, 0f);
        block.transform.localScale = Vector3.one * (_cellSize * scale);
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
