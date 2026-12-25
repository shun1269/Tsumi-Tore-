using UnityEngine;
using UnityEngine.XR;

public class GameContext
{
    // シーンをまたいで同じ内容を使うため、全シーンの LifetimeScope にこのインスタンスを登録する
    public static readonly GameContext Shared = new GameContext();

    // どのモードを選んだかの情報を格納
    public GameMode SelectedMode { get; set; } = GameMode.Kuruma;

    // ここにシーン間で供する情報を追加できる
}

