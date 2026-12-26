using System.Collections.Generic;
using UnityEngine;
using VContainer;

public class PracticeSceneDebugController : MonoBehaviour
{
    private const float GuideLineWidth = 0.1f; // 1マスに対する太さ
    private static readonly Color GuideLineColor = Color.white;
    private static readonly Color GuideFillColor = new Color(1f, 1f, 1f, 0.12f);
    private static readonly Vector2Int[] Sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    private static readonly Color BoardColor = new Color32(0x16, 0x1A, 0x23, 0xFF);
    private static readonly Color BoardCellColor = new Color(1f, 1f, 1f, 0.03f);
    private static readonly Color FrameColor = new Color32(0x4A, 0x53, 0x66, 0xFF);
    private const float BlockScale = 0.94f; // マスの境目が見えるよう少し小さくする
    private const float FrameWidth = 0.12f; // 1マスに対する太さ

    // ホールドとNEXTの中心（マス単位）。文字の位置は UISetup 側で合わせている
    private static readonly Vector2 HoldCenter = new Vector2(-5.5f, 17.4f);
    private static readonly Vector2 NextCenter = new Vector2(13.5f, 17.4f);
    private static readonly Vector2 PreviewSize = new Vector2(5f, 3f);

    [SerializeField] private PracticeHud _hud;
    [SerializeField] private SceneFader _fader;
    [SerializeField] private GameObject _minoPrefab;
    [SerializeField] private Vector2Int _spawnPosition = new Vector2Int(4, 18);
    [SerializeField] private Vector3 _boardOrigin = new Vector3(-2.25f, -4.5f, 0f);
    [SerializeField] private float _cellSize = 0.5f;
    [SerializeField] private int _visibleRows = Field.HEIGHT;
    [SerializeField] private int _nextCount = 5;

    // ブロックは使い回し、足りないときだけ生成する
    private readonly List<SpriteRenderer> _blocks = new List<SpriteRenderer>();
    private int _usedBlockCount;
    private int _backgroundBlockCount; // 先頭のこの数は、描き直さない背景に使う
    private Field _field;
    private PlaySession _session;
    private PracticeSession _practice;
    private GameContext _context;
    private bool _showsGuide;

    [Inject]
    public void Construct(Field field, PlaySession session, PracticeSession practice, GameContext context)
    {
        _practice = practice;
        _context = context;
        _field = field;
        _session = session;
    }

    private void Start()
    {
        if (_hud == null || !_hud.IsSetUp)
        {
            Debug.LogError("UIがないか、古いままです。メニューの Tools > 積みトレ > UIをセットアップ を実行してください。", this);
            enabled = false;
            return;
        }

        _hud.NextRequested += StartNext;
        _hud.RetryRequested += Retry;
        _hud.ContinueRequested += Continue;
        _hud.TitleRequested += ReturnToTitle;
        _hud.IsContinuous = _context.IsContinuous;
        _hud.ContinuousChanged += isOn => _context.IsContinuous = isOn;

        DrawBackground();
        StartMode(_context.SelectedMode);
    }

    private void StartMode(GameMode mode)
    {
        _showsGuide = false;
        _practice.Start(mode, _spawnPosition);
        RefreshVisuals();
    }

    private void StartNext()
    {
        _practice.Start(_practice.Mode, _spawnPosition);
        RefreshVisuals();
    }

    private void Retry()
    {
        _practice.Retry();
        RefreshVisuals();
    }

    private void Continue()
    {
        _practice.Continue();
        RefreshVisuals();
    }

    private void ReturnToTitle()
    {
        _fader.LoadScene("Title");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToTitle();
            return;
        }

        if (HandleMenuKeys())
        {
            return;
        }

        if (!_practice.Tick(ReadInput(), Time.deltaTime))
        {
            return;
        }

        RefreshVisuals();
        if (_practice.State == GameState.Result_Success && _context.IsContinuous)
        {
            StartNext(); // 結果のカードは、表示される前に取り消される
        }
    }

    // モード切替・やり直し・お手本表示のキーを処理する。何か押されたら true を返す。
    private bool HandleMenuKeys()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) StartMode(GameMode.Kuruma);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) StartMode(GameMode.Lime);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) StartMode(GameMode.Random);
        else if (Input.GetKeyDown(KeyCode.Alpha0)) StartMode(GameMode.Free);
        else if (Input.GetKeyDown(KeyCode.R)) StartNext();
        else if (Input.GetKeyDown(KeyCode.T)) Retry();
        else if (Input.GetKeyDown(KeyCode.F) && _practice.State == GameState.Result_Success) Continue();
        else if (Input.GetKeyDown(KeyCode.G)) ToggleGuide();
        else if (Input.GetKeyDown(KeyCode.L)) _hud.IsContinuous = !_hud.IsContinuous;
        else return false;

        return true;
    }

    private void ToggleGuide()
    {
        _showsGuide = !_showsGuide;
        RefreshVisuals();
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
        _usedBlockCount = _backgroundBlockCount;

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
            DrawPreview(_session.HeldMino, HoldCenter, heldColor);
        }

        int nextIndex = 0;
        foreach (Tetrimino next in _session.PeekNext(_nextCount))
        {
            DrawPreview(next, NextCenter + Vector2.down * (nextIndex * PreviewSize.y), GetColor(next.Type));
            nextIndex++;
        }

        for (int i = _usedBlockCount; i < _blocks.Count; i++)
        {
            _blocks[i].gameObject.SetActive(false);
        }

        _hud.Render(_practice, _session, _showsGuide);
    }

    // 盤面とホールド・NEXTの下地を描く。動かないので最初に1回だけ描く
    private void DrawBackground()
    {
        _usedBlockCount = 0;

        var boardCenter = new Vector2((Field.WIDTH - 1) / 2f, (_visibleRows - 1) / 2f);
        DrawRect(boardCenter, new Vector2(Field.WIDTH, _visibleRows), BoardColor, -4);
        for (int y = 0; y < _visibleRows; y++)
        {
            for (int x = 0; x < Field.WIDTH; x++)
            {
                DrawBlock(new Vector2Int(x, y), BoardCellColor, -3);
            }
        }

        // 枠は左右と下だけに引く
        float sideOffset = (Field.WIDTH + FrameWidth) / 2f;
        var sideSize = new Vector2(FrameWidth, _visibleRows);
        DrawRect(boardCenter + Vector2.left * sideOffset, sideSize, FrameColor, -2);
        DrawRect(boardCenter + Vector2.right * sideOffset, sideSize, FrameColor, -2);
        DrawRect(new Vector2(boardCenter.x, -0.5f - FrameWidth / 2f),
            new Vector2(Field.WIDTH + FrameWidth * 2f, FrameWidth), FrameColor, -2);

        DrawRect(HoldCenter, PreviewSize, BoardColor, -4);
        DrawRect(NextCenter + Vector2.down * (PreviewSize.y * (_nextCount - 1) / 2f),
            new Vector2(PreviewSize.x, PreviewSize.y * _nextCount), BoardColor, -4);

        _backgroundBlockCount = _usedBlockCount;
    }

    // TSDの直前までに積む形を、色分けせずに薄い影と外枠で描く
    private void DrawGuide()
    {
        if (!_showsGuide || _practice.State != GameState.PracticePhase1_BuildTSD)
        {
            return;
        }

        DpcTemplate template = _practice.Template;
        foreach (Vector2Int cell in template.StackCells)
        {
            DrawRect(cell, Vector2.one, GuideFillColor, -1);

            // 積む形の外側に面した辺だけに線を引く
            foreach (Vector2Int side in Sides)
            {
                if (template.IsStackCell(cell + side))
                {
                    continue;
                }

                // 角で線が途切れないよう、線の太さの分だけ長くする
                float length = 1f + GuideLineWidth;
                Vector2 size = side.x != 0
                    ? new Vector2(GuideLineWidth, length)
                    : new Vector2(length, GuideLineWidth);
                DrawRect(cell + (Vector2)side * 0.5f, size, GuideLineColor, 2);
            }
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

    // ミノの種類によらず、見た目の中心が center に来るように描く
    private void DrawPreview(Tetrimino mino, Vector2 center, Color color)
    {
        Vector2Int[] offsets = mino.Data.GetOffsets(RotationState.North);
        Vector2 min = offsets[0];
        Vector2 max = offsets[0];
        foreach (Vector2Int offset in offsets)
        {
            min = Vector2.Min(min, offset);
            max = Vector2.Max(max, offset);
        }

        Vector2 origin = center - (min + max) / 2f;
        foreach (Vector2Int offset in offsets)
        {
            DrawRect(origin + offset, Vector2.one * BlockScale, color, 0);
        }
    }

    private void DrawBlock(Vector2Int gridPosition, Color color, int sortingOrder)
    {
        DrawRect(gridPosition, Vector2.one * BlockScale, color, sortingOrder);
    }

    // center と size はマス単位
    private void DrawRect(Vector2 center, Vector2 size, Color color, int sortingOrder)
    {
        if (_usedBlockCount == _blocks.Count)
        {
            _blocks.Add(Instantiate(_minoPrefab, transform).GetComponent<SpriteRenderer>());
        }

        SpriteRenderer block = _blocks[_usedBlockCount++];
        block.gameObject.SetActive(true);
        block.transform.position = _boardOrigin + new Vector3(center.x * _cellSize, center.y * _cellSize, 0f);
        block.transform.localScale = new Vector3(size.x * _cellSize, size.y * _cellSize, 1f);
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
            default: return Color.gray;
        }
    }
}
