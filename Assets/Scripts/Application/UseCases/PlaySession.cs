using System.Collections.Generic;
using UnityEngine;
using VContainer;

/// <summary>
/// 1プレイ分の進行（出現・操作・落下・固定・ホールド）を管理する。
/// 入力の読み取りと描画は呼び出し側が行う。
/// </summary>
public class PlaySession
{
    private readonly Field _field;
    private readonly MoveUseCase _moveUseCase;
    private readonly RotateUseCase _rotateUseCase;
    private readonly MinoGenerator _minoGenerator;
    private readonly GameSettings _settings;
    private readonly AutoRepeat _autoRepeat = new AutoRepeat();

    private Vector2Int _spawnPosition;
    private float _fallTimer;
    private float _lockTimer;
    private int _lockMoveCount; // 接地後に移動・回転した回数
    private int _lowestY; // 今のミノが到達した一番低い位置
    private bool _hasLanded;
    private bool _lastMoveWasRotation; // Tスピン判定用。最後に成功した操作が回転か

    public Tetrimino CurrentMino { get; private set; }
    public Tetrimino HeldMino { get; private set; }
    public bool CanHold { get; private set; }
    public bool IsGameOver { get; private set; }
    public int PlacedCount { get; private set; }
    public LockResult LastLock { get; private set; }

    [Inject]
    public PlaySession(
        Field field,
        MoveUseCase moveUseCase,
        RotateUseCase rotateUseCase,
        MinoGenerator minoGenerator,
        GameSettings settings)
    {
        _field = field;
        _moveUseCase = moveUseCase;
        _rotateUseCase = rotateUseCase;
        _minoGenerator = minoGenerator;
        _settings = settings;
    }

    /// <summary>
    /// 盤面を空にして始める。heldType を指定すると、そのミノをホールドした状態で始まる。
    /// </summary>
    public void Start(Vector2Int spawnPosition, IEnumerable<MinoType> sequence, MinoType heldType = MinoType.None)
    {
        _spawnPosition = spawnPosition;
        _field.Reset();
        _minoGenerator.Reset(sequence);
        _autoRepeat.Reset();
        HeldMino = heldType == MinoType.None ? null : _minoGenerator.Create(heldType);
        PlacedCount = 0;
        LastLock = default;
        CanHold = true;
        IsGameOver = false;
        Spawn(_minoGenerator.GetNextMino());
    }

    public IEnumerable<Tetrimino> PeekNext(int count)
    {
        return _minoGenerator.PeekNext(count);
    }

    /// <summary>
    /// 今のミノを真下に落としたときの位置（ゴーストの位置）
    /// </summary>
    public Vector2Int GetLandingPosition()
    {
        Vector2Int position = CurrentMino.Position;
        while (_field.CanPlace(CurrentMino, position + Vector2Int.down, CurrentMino.Rotation))
        {
            position += Vector2Int.down;
        }

        return position;
    }

    /// <summary>
    /// 1フレーム進める。盤面の見た目が変わったら true を返す。
    /// </summary>
    public bool Tick(PlayInput input, float deltaTime)
    {
        if (IsGameOver || CurrentMino == null)
        {
            return false;
        }

        bool changed = false;

        if (input.HoldPressed && CanHold)
        {
            Hold();
            changed = true;
            if (IsGameOver)
            {
                return true;
            }
        }

        if (input.RotateClockwisePressed)
        {
            changed |= TryRotate(true);
        }

        if (input.RotateCounterClockwisePressed)
        {
            changed |= TryRotate(false);
        }

        int steps = _autoRepeat.Update(input, deltaTime, _settings.DAS_Delay, _settings.ARR_Speed);
        Vector2Int direction = steps < 0 ? Vector2Int.left : Vector2Int.right;
        for (int i = 0; i < Mathf.Abs(steps); i++)
        {
            if (!ExtendLockDownIf(_moveUseCase.TryMove(CurrentMino, direction)))
            {
                break;
            }

            _lastMoveWasRotation = false;
            changed = true;
        }

        if (input.HardDropPressed)
        {
            Vector2Int landingPosition = GetLandingPosition();
            if (landingPosition.y != CurrentMino.Position.y)
            {
                CurrentMino.Position = landingPosition;
                _lastMoveWasRotation = false;
            }

            LockCurrentMino();
            return true;
        }

        changed |= UpdateFall(input, deltaTime);
        changed |= UpdateLockDown(deltaTime);
        return changed;
    }

    private bool UpdateFall(PlayInput input, float deltaTime)
    {
        float interval = input.SoftDropHeld
            ? Mathf.Min(_settings.SoftDrop_Interval, _settings.Fall_Interval)
            : _settings.Fall_Interval;

        // 押した瞬間に必ず1マス落とす
        _fallTimer = input.SoftDropPressed ? interval : _fallTimer + deltaTime;

        bool moved = false;
        while (_fallTimer >= interval)
        {
            if (!_moveUseCase.TryMove(CurrentMino, Vector2Int.down))
            {
                _fallTimer = 0f;
                break;
            }

            _fallTimer -= interval;
            moved = true;
            _lastMoveWasRotation = false;

            // これまでより低い位置に落ちたら、固定までの猶予を元に戻す
            if (CurrentMino.Position.y < _lowestY)
            {
                ResetLockDown(CurrentMino.Position.y);
            }
        }

        return moved;
    }

    private bool UpdateLockDown(float deltaTime)
    {
        if (_field.CanPlace(CurrentMino, CurrentMino.Position + Vector2Int.down, CurrentMino.Rotation))
        {
            return false; // 空中にいる
        }

        if (!_hasLanded)
        {
            _hasLanded = true; // 猶予は接地した次のフレームから数える
            return false;
        }

        _lockTimer += deltaTime;
        if (_lockTimer < _settings.LockDown_Time && _lockMoveCount < _settings.LockDown_MoveLimit)
        {
            return false;
        }

        LockCurrentMino();
        return true;
    }

    private bool TryRotate(bool isClockwise)
    {
        if (!ExtendLockDownIf(_rotateUseCase.TryRotate(CurrentMino, isClockwise)))
        {
            return false;
        }

        _lastMoveWasRotation = true;
        return true;
    }

    // 移動・回転に成功したら、回数制限の範囲で固定までの猶予を延ばす
    private bool ExtendLockDownIf(bool succeeded)
    {
        if (succeeded && _hasLanded)
        {
            _lockMoveCount++;
            _lockTimer = 0f;
        }

        return succeeded;
    }

    private void Hold()
    {
        Tetrimino next = HeldMino ?? _minoGenerator.GetNextMino();
        HeldMino = CurrentMino;
        HeldMino.Rotation = RotationState.North;
        Spawn(next);
        CanHold = false; // 次のミノが出るまで再ホールド不可
    }

    private void LockCurrentMino()
    {
        bool isTSpin = IsTSpin();
        _field.PlaceMino(CurrentMino);
        int linesCleared = _field.ClearFullLines();
        PlacedCount++;
        LastLock = new LockResult
        {
            Type = CurrentMino.Type,
            LinesCleared = linesCleared,
            IsTSpin = isTSpin,
            IsPerfectClear = linesCleared > 0 && _field.IsEmpty(),
        };
        CanHold = true;
        Spawn(_minoGenerator.GetNextMino());
    }

    // 最後の操作が回転で、Tの中心の斜め4マスのうち3マス以上が埋まっていればTスピン
    private bool IsTSpin()
    {
        if (CurrentMino.Type != MinoType.T || !_lastMoveWasRotation)
        {
            return false;
        }

        int occupiedCorners = 0;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                if (_field.IsCellOccupied(CurrentMino.Position + new Vector2Int(x, y)))
                {
                    occupiedCorners++;
                }
            }
        }

        return occupiedCorners >= 3;
    }

    private void Spawn(Tetrimino mino)
    {
        mino.Position = _spawnPosition;
        mino.Rotation = RotationState.North;
        _fallTimer = 0f;
        _lastMoveWasRotation = false;
        ResetLockDown(mino.Position.y);

        IsGameOver = !_field.CanPlace(mino, mino.Position, mino.Rotation);
        CurrentMino = IsGameOver ? null : mino;
    }

    private void ResetLockDown(int lowestY)
    {
        _lowestY = lowestY;
        _lockTimer = 0f;
        _lockMoveCount = 0;
        _hasLanded = false;
    }
}
