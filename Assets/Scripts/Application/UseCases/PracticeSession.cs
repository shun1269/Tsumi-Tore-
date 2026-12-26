using System.Collections.Generic;
using UnityEngine;
using VContainer;

/// <summary>
/// DPC練習の進行。繰り越しのミノを1つホールドした状態から始め、
/// 8ミノ以内にTSD、続けて合計15ミノ以内にパーフェクトクリアを取れたら成功とする。
/// </summary>
public class PracticeSession
{
    // 繰り越しの1ミノ + 1巡 = 8ミノでTSD。さらにもう1巡を使ってパフェを取る
    public const int TsdMinoLimit = 8;
    public const int PerfectClearMinoLimit = 15;

    private const int BagCount = 3; // パフェまでの2巡 + NEXTに見える分

    // ライムのO繰り越しは参考ページに形がないため、S・Zだけにする
    private static readonly MinoType[] LimeCarries = { MinoType.S, MinoType.Z };
    private static readonly MinoType[] AllCarries = { MinoType.S, MinoType.Z, MinoType.O };

    private readonly PlaySession _playSession;
    private readonly MinoGenerator _minoGenerator;

    private Vector2Int _spawnPosition;
    private List<MinoType> _sequence;

    public GameMode Mode { get; private set; }
    public GameState State { get; private set; }
    public string ResultMessage { get; private set; }

    /// <summary>繰り越しのミノ。自由プレイでは None</summary>
    public MinoType CarriedMino { get; private set; }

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
        _sequence = _minoGenerator.CreateBag();
        CarriedMino = MinoType.None;
        Template = null;

        if (mode != GameMode.Free)
        {
            MinoType[] carries = mode == GameMode.Lime ? LimeCarries : AllCarries;
            CarriedMino = carries[Random.Range(0, carries.Length)];

            // 選んだDPCを必ず組めるツモ順になるまで引き直す
            while ((Template = FindTemplate(mode, CarriedMino, _sequence)) == null)
            {
                _sequence = _minoGenerator.CreateBag();
            }
        }

        for (int i = 1; i < BagCount; i++)
        {
            _sequence.AddRange(_minoGenerator.CreateBag());
        }

        Retry();
    }

    /// <summary>同じツモ順で最初からやり直す</summary>
    public void Retry()
    {
        ResultMessage = "";
        State = Mode == GameMode.Free ? GameState.FreePlay : GameState.PracticePhase1_BuildTSD;
        _playSession.Start(_spawnPosition, _sequence, CarriedMino);
    }

    /// <summary>成功したあと、盤面・ホールド・ツモを引き継いで自由に続ける</summary>
    public void Continue()
    {
        if (State == GameState.Result_Success)
        {
            State = GameState.FreePlay;
        }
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

        if (State != GameState.FreePlay)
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

    /// <summary>
    /// 繰り越しと1巡目の並びから、必ず組める形を探す。なければ null を返す。
    /// S繰り越しは O→S の順ならくるま、S→O の順ならライム。Z繰り越しはその左右反転。
    /// O繰り越しは O→S ならくるま、O→Z ならその左右反転。
    /// </summary>
    private static DpcTemplate FindTemplate(GameMode mode, MinoType carriedMino, List<MinoType> bag)
    {
        // O繰り越しはどちら向きもありえるので、SとZのうち後に来る方に合わせる
        bool isMirrored = carriedMino == MinoType.Z
            || (carriedMino == MinoType.O && ComesFirst(bag, MinoType.S, MinoType.Z));
        bool isKuruma = ComesFirst(bag, MinoType.O, isMirrored ? MinoType.Z : MinoType.S);

        if (isKuruma)
        {
            return mode == GameMode.Lime ? null
                : isMirrored ? DpcTemplate.MirroredKuruma : DpcTemplate.Kuruma;
        }

        return mode == GameMode.Kuruma || carriedMino == MinoType.O ? null
            : isMirrored ? DpcTemplate.MirroredLime : DpcTemplate.Lime;
    }

    private static bool ComesFirst(List<MinoType> bag, MinoType first, MinoType second)
    {
        return bag.IndexOf(first) < bag.IndexOf(second);
    }
}
