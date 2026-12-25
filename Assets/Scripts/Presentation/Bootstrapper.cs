using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ビルドの最初のシーンから、タイトルへ進む。
/// </summary>
public class Bootstrapper : MonoBehaviour
{
    private void Start()
    {
        SceneManager.LoadScene("Title");
    }
}
