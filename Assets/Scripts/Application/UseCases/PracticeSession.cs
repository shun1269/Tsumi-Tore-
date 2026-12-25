using System.Collections.Generic;
using UnityEngine;
using VContainer;

/// <summary>
/// DPC練習の進行。Sを1つホールドした状態から始め、
/// 8ミノ以内にTSD、続けて合計15ミノ以内にパーフェクトクリアを取れたら成功とする。
/// </summary>
public class PracticeSession
{
    // 繰り越しのS + 1巡 = 8ミノでTSD。さらにもう1巡を使ってパフェを取る
    public const int TsdMinoLimit = 8;
    public const int PerfectClearMinoLimit = 15;

    private const int BagCount = 3; // パフェまでの2巡 + NEXTに見える分
    private const MinoType CarriedMino = MinoType.S;

    private readonly PlaySession _playSession;
    private readonly MinoGenerator _minoGenerator;

    private Vector2Int _spawnPosition;
    private List<MinoType> _sequence;

    public GameMode Mode { get; private set; }
    public GameState State { get; private set; }
    public string ResultMessage { get; private set; }

    /// <summary>今のツモ順で組むべき形。自由プレイでは null</summary>
    public DpcTemplate Template { get; private set; }

    [Inject]
    public PracticeSession(PlaySession playSession, MinoGenerator minoGenerator)
    {
        _playSession = playSession;
        _minoGenerator = minoGenerator;
    }

    /// <summary>新しいツモ順で始める</summary>
    public void Start(GameMode mode, Vector2Int spawnPosition)
    {
        Mode = mode;
        _spawnPosition = spawnPosition;
        _sequence = CreateSequence(mode);
        Template = mode == GameMode.Free ? null
            : ComesFirst(_sequence, MinoType.O, MinoType.S) ? DpcTemplate.Kuruma
            : DpcTemplate.Lime;
        Retry();
    }

    /// <summary>同じツモ順で最初からやり直す</summary>
    public void Retry()
    {
        ResultMessage = "";
        State = Mode == GameMode.Free ? GameState.FreePlay : GameState.PracticePhase1_BuildTSD;
        _playSession.Start(_spawnPosition, _sequence, Mode == GameMode.Free ? MinoType.None : CarriedMino);
    }

    /// <summary>1フレーム進める。盤面の見た目が変わったら true を返す。</summary>
    public bool Tick(PlayInput input, float deltaTime)
    {
        if (State == GameState.Result_Success || State == GameState.Result_Failed)
        {
            return false;
        }

        int placedCount = _playSession.PlacedCount;
        bool changed = _playSession.Tick(input, deltaTime);

        if (Mode != GameMode.Free)
        {
            if (_playSession.PlacedCount > placedCount)
            {
                Judge(_playSession.LastLock);
            }

            if (_playSession.IsGameOver && State != GameState.Result_Success)
            {
                Finish(GameState.Result_Failed, "ミノを置けなくなりました");
            }
        }

        return changed;
    }

    private void Judge(LockResult result)
    {
        if (State == GameState.PracticePhase1_BuildTSD)
        {
            if (result.IsTSpin && result.LinesCleared == 2)
            {
                State = GameState.PracticePhase2_BuildPC;
            }
            else if (result.LinesCleared > 0)
            {
                Finish(GameState.Result_Failed, "TSDより先に、別の形でラインを消しました");
            }
            else if (_playSession.PlacedCount >= TsdMinoLimit)
            {
                Finish(GameState.Result_Failed, $"{TsdMinoLimit}ミノ以内にTSDを打てませんでした");
            }

            return;
        }

        if (result.IsPerfectClear)
        {
            Finish(GameState.Result_Success, "TSD → パーフェクトクリア達成！");
        }
        else if (_playSession.PlacedCount >= PerfectClearMinoLimit)
        {
            Finish(GameState.Result_Failed, "パーフェクトクリアを取れませんでした");
        }
    }

    private void Finish(GameState state, string message)
    {
        State = state;
        ResultMessage = message;
    }

    private List<MinoType> CreateSequence(GameMode mode)
    {
        List<MinoType> sequence = _minoGenerator.CreateBag();

        // くるまはOがSより先、ライムはSがOより先のときに必ず組める
        bool needsSwap = (mode == GameMode.Kuruma && !ComesFirst(sequence, MinoType.O, MinoType.S))
            || (mode == GameMode.Lime && !ComesFirst(sequence, MinoType.S, MinoType.O));
        if (needsSwap)
        {
            int o = sequence.IndexOf(MinoType.O);
            int s = sequence.IndexOf(MinoType.S);
            sequence[o] = MinoType.S;
            sequence[s] = MinoType.O;
        }

        for (int i = 1; i < BagCount; i++)
        {
            sequence.AddRange(_minoGenerator.CreateBag());
        }

        return sequence;
    }

    private static bool ComesFirst(List<MinoType> sequence, MinoType first, MinoType second)
    {
        return sequence.IndexOf(first) < sequence.IndexOf(second);
    }
}
