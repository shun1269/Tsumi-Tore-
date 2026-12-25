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

    public Tetrimino CurrentMino { get; private set; }
    public Tetrimino HeldMino { get; private set; }
    public bool CanHold { get; private set; }
    public bool IsGameOver { get; private set; }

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

    public void Start(Vector2Int spawnPosition)
    {
        _spawnPosition = spawnPosition;
        _field.Reset();
        _minoGenerator.Reset();
        _autoRepeat.Reset();
        HeldMino = null;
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
            changed |= ExtendLockDownIf(_rotateUseCase.TryRotate(CurrentMino, true));
        }

        if (input.RotateCounterClockwisePressed)
        {
            changed |= ExtendLockDownIf(_rotateUseCase.TryRotate(CurrentMino, false));
        }

        int steps = _autoRepeat.Update(input, deltaTime, _settings.DAS_Delay, _settings.ARR_Speed);
        Vector2Int direction = steps < 0 ? Vector2Int.left : Vector2Int.right;
        for (int i = 0; i < Mathf.Abs(steps); i++)
        {
            if (!ExtendLockDownIf(_moveUseCase.TryMove(CurrentMino, direction)))
            {
                break;
            }

            changed = true;
        }

        if (input.HardDropPressed)
        {
            CurrentMino.Position = GetLandingPosition();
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
        _field.PlaceMino(CurrentMino);
        _field.ClearFullLines();
        CanHold = true;
        Spawn(_minoGenerator.GetNextMino());
    }

    private void Spawn(Tetrimino mino)
    {
        mino.Position = _spawnPosition;
        mino.Rotation = RotationState.North;
        _fallTimer = 0f;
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
