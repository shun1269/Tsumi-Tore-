using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

/// <summary>
/// タイトル画面。練習するDPCを選び、練習シーンへ進む。
/// </summary>
public class TitleController : MonoBehaviour
{
    private const string PracticeSceneName = "PracticeScene";
    private const float ReferenceHeight = 720f; // この高さを基準に、画面サイズに合わせて拡大縮小する

    private static readonly GameMode[] Modes = { GameMode.Kuruma, GameMode.Lime };
    private static readonly string[] Labels =
    {
        "くるまDPC\n<size=18>S・Z・O 繰り越し</size>",
        "ライムDPC\n<size=18>S・Z 繰り越し</size>",
    };

    private GameContext _context;
    private int _selectedIndex;

    [Inject]
    public void Construct(GameContext context)
    {
        _context = context;
        _selectedIndex = Mathf.Max(0, System.Array.IndexOf(Modes, context.SelectedMode)); // 前回選んだものを選んでおく
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            _selectedIndex = (_selectedIndex + Modes.Length - 1) % Modes.Length;
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            _selectedIndex = (_selectedIndex + 1) % Modes.Length;
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            StartPractice(Modes[_selectedIndex]);
        }
    }

    private void OnGUI()
    {
        float scale = Screen.height / ReferenceHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter };
        var textStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        var buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 32, richText = true };

        GUI.Label(new Rect(0, 110, width, 100), "積みトレ", titleStyle);
        GUI.Label(new Rect(0, 220, width, 40), "練習するDPCを選んでください", textStyle);

        const float buttonWidth = 420f;
        const float buttonHeight = 100f;
        for (int i = 0; i < Modes.Length; i++)
        {
            var rect = new Rect((width - buttonWidth) / 2f, 300 + i * 125, buttonWidth, buttonHeight);
            GUI.backgroundColor = i == _selectedIndex ? Color.yellow : Color.white;
            if (GUI.Button(rect, Labels[i], buttonStyle))
            {
                StartPractice(Modes[i]);
            }
        }

        GUI.backgroundColor = Color.white;
        GUI.Label(new Rect(0, 570, width, 40), "クリック、または ↑↓ で選んで Enter", textStyle);
    }

    private void StartPractice(GameMode mode)
    {
        _context.SelectedMode = mode;
        SceneManager.LoadScene(PracticeSceneName);
    }
}
