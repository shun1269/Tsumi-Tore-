using VContainer;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using TMPro;

public class MinoGenerator
{
    private readonly TetriminoData[] _allTetriminoData;
    private readonly Queue<Tetrimino> _nextQueue = new Queue<Tetrimino>();
    private readonly List<MinoType> _bag = new List<MinoType>();

    [Inject]
    public MinoGenerator(TetriminoData[] allTetriminoData)
    {
        _allTetriminoData = allTetriminoData;

        // バッグの初期化
        foreach(var data in _allTetriminoData)
        {
            _bag.Add(data.Type);
        }

        RefillNextQueue();
    }

    // キューを捨てて、指定した並びから始める（使い切った後は通常のバッグが続く）
    public void Reset(IEnumerable<MinoType> sequence)
    {
        _nextQueue.Clear();
        Enqueue(sequence);
    }

    // 7種1巡をシャッフルした並びを作る
    public List<MinoType> CreateBag()
    {
        for(int i=_bag.Count -1; i>0; i--)
        {
            int j = Random.Range(0, i + 1);
            var temp = _bag[i];
            _bag[i] = _bag[j];
            _bag[j] = temp;
        }

        return new List<MinoType>(_bag);
    }

    public Tetrimino Create(MinoType type)
    {
        return new Tetrimino(_allTetriminoData.First(t => t.Type == type));
    }

    // 次に来るミノを、取り出さずに先頭から count 個見る
    public IEnumerable<Tetrimino> PeekNext(int count)
    {
        return _nextQueue.Take(count);
    }

    public Tetrimino GetNextMino()
    {
        if (_nextQueue.Count <= 7)
        {
            RefillNextQueue();
        }

        return _nextQueue.Dequeue();
    }

    private void RefillNextQueue()
    {
        Enqueue(CreateBag());
    }

    private void Enqueue(IEnumerable<MinoType> types)
    {
        foreach (var type in types)
        {
            _nextQueue.Enqueue(Create(type));
        }
    }
}
