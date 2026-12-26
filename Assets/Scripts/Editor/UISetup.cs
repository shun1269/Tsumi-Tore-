using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// TextMeshPro の必須素材とフォントを用意し、タイトルと練習シーンに UI を配置する。
/// 何度実行しても同じ結果になる。実行すると、シーン内の「UI」以下は作り直される。
/// </summary>
public static class UISetup
{
    private const string MenuPath = "Tools/積みトレ/UIをセットアップ";
    private const string EssentialsMarkerPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    private const string EssentialsPackagePath = "Package Resources/TMP Essential Resources.unitypackage";
    private const string FontFolder = "Assets/Fonts/";
    private const string RoundedSpritePath = "Assets/Graphics/UI/RoundedRect.png";
    private const string TitleScenePath = "Assets/Scenes/Title.unity";
    private const string PracticeScenePath = "Assets/Scenes/PracticeScene.unity";

    // 練習シーンにこの項目がなければ、UI が未作成か古いと判断する。UI に部品を足したら、その項目名に変える
    private const string LayoutMarker = "_continuousOnText:";
    private const string PromptedKey = "UISetup.Prompted" + LayoutMarker;

    private static readonly Color BackgroundColor = new Color32(0x0F, 0x12, 0x18, 0xFF);
    private static readonly Color PanelColor = new Color32(0x1C, 0x21, 0x2C, 0xFF);
    private static readonly Color LineColor = new Color32(0x3A, 0x42, 0x54, 0xFF);
    private static readonly Color TextColor = new Color32(0xF2, 0xF4, 0xF8, 0xFF);
    private static readonly Color SubTextColor = new Color32(0x9A, 0xA3, 0xB5, 0xFF);
    private static readonly Color AccentColor = new Color32(0x4C, 0xC9, 0xF0, 0xFF);

    private const float CornerRadius = 20f; // RoundedRect の角丸の半径（等倍のとき）

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);

    private static TMP_FontAsset _mediumFont;
    private static TMP_FontAsset _boldFont;
    private static Sprite _rounded;

    // UI が未作成か古ければ、エディタを開いたときやスクリプトの更新時に一度だけ案内する
    [InitializeOnLoadMethod]
    private static void PromptIfNeeded()
    {
        if (Application.isBatchMode || SessionState.GetBool(PromptedKey, false))
        {
            return;
        }

        EditorApplication.delayCall += () =>
        {
            if (File.ReadAllText(PracticeScenePath).Contains(LayoutMarker) || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            SessionState.SetBool(PromptedKey, true);
            if (EditorUtility.DisplayDialog("積みトレ",
                "UIの準備がまだか、古いままです。今セットアップしますか？\n\nあとからメニューの Tools > 積みトレ でも実行できます。",
                "セットアップする", "あとで"))
            {
                Run();
            }
        };
    }

    [MenuItem(MenuPath)]
    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("積みトレ", "再生を止めてから実行してください。", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (File.Exists(EssentialsMarkerPath))
        {
            Build();
            return;
        }

        // TextMeshPro のシェーダーと設定を取り込む。取り込みが終わってから続きを行う
        string package = Path.Combine(Path.GetFullPath("Packages/com.unity.ugui"), EssentialsPackagePath);
        if (!File.Exists(package))
        {
            EditorUtility.DisplayDialog("積みトレ",
                "Window > TextMeshPro > Import TMP Essential Resources を実行してから、もう一度お試しください。", "OK");
            return;
        }

        AssetDatabase.importPackageCompleted += OnEssentialsImported;
        AssetDatabase.ImportPackage(package, false);
    }

    private static void OnEssentialsImported(string packageName)
    {
        AssetDatabase.importPackageCompleted -= OnEssentialsImported;
        EditorApplication.delayCall += Build;
    }

    private static void Build()
    {
        string originalScenePath = SceneManager.GetActiveScene().path;

        ImportRoundedSprite();
        BuildTitle();
        BuildPractice();
        AssetDatabase.SaveAssets();

        if (!string.IsNullOrEmpty(originalScenePath))
        {
            EditorSceneManager.OpenScene(originalScenePath);
        }

        Debug.Log("積みトレ: UIのセットアップが終わりました。");
    }

    // ---- 素材 ----

    // シーンを開くと、使われていない素材はメモリから外されて参照が切れるため、開いた後に毎回読み込む
    private static void LoadAssets()
    {
        _mediumFont = LoadOrCreateFont("Medium");
        _boldFont = LoadOrCreateFont("Bold");
        _rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
        if (_rounded == null)
        {
            throw new System.InvalidOperationException($"{RoundedSpritePath} を読み込めません。");
        }
    }

    private static void ImportRoundedSprite()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(RoundedSpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 200f;
        importer.spriteBorder = new Vector4(40f, 40f, 40f, 40f);
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static string GetFontAssetPath(string weight)
    {
        return $"{FontFolder}ZenKakuGothicNew-{weight} SDF.asset";
    }

    private static TMP_FontAsset LoadOrCreateFont(string weight)
    {
        string path = GetFontAssetPath(weight);
        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fontAsset != null)
        {
            return fontAsset;
        }

        // 使う文字はその場で追加されるので、日本語を自由に表示できる
        var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}ZenKakuGothicNew-{weight}.ttf");
        fontAsset = TMP_FontAsset.CreateFontAsset(
            font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);

        AssetDatabase.CreateAsset(fontAsset, path);
        fontAsset.material.name = Path.GetFileNameWithoutExtension(path) + " Material";
        fontAsset.atlasTexture.name = Path.GetFileNameWithoutExtension(path) + " Atlas";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);

        var ascii = new StringBuilder();
        for (char c = ' '; c <= '~'; c++)
        {
            ascii.Append(c);
        }

        fontAsset.TryAddCharacters(ascii.ToString());
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return fontAsset;
    }

    // ---- タイトル ----

    private static void BuildTitle()
    {
        Scene scene = EditorSceneManager.OpenScene(TitleScenePath);
        LoadAssets();
        RectTransform canvas = PrepareScene(scene);

        TMP_Text title = CreateText(canvas, "Title", "積みトレ", _boldFont, 128, TextColor,
            Center, new Vector2(0, 300), new Vector2(1200, 180), TextAlignmentOptions.Center);
        title.characterSpacing = 8f;
        TMP_Text subtitle = CreateText(canvas, "Subtitle", "練習するDPCを選んでください", _mediumFont, 32, SubTextColor,
            Center, new Vector2(0, 180), new Vector2(1200, 60), TextAlignmentOptions.Center);

        Button kuruma = CreateModeButton(canvas, "KurumaButton", -250, DpcTemplate.Kuruma, "S・Z・O 繰り越し");
        Button lime = CreateModeButton(canvas, "LimeButton", 250, DpcTemplate.Lime, "S・Z 繰り越し");
        SetHorizontalNavigation(kuruma, lime);

        TMP_Text hint = CreateText(canvas, "Hint", "← → で選択　　Enter で決定", _mediumFont, 24, SubTextColor,
            Center, new Vector2(0, -340), new Vector2(1200, 50), TextAlignmentOptions.Center);

        SceneFader fader = CreateFader(canvas);

        var controller = FindInScene<TitleController>();
        SetReference(controller, "_kurumaButton", kuruma);
        SetReference(controller, "_limeButton", lime);
        SetReference(controller, "_fader", fader);
        SetReferences(controller, "_entranceGroups",
            title.gameObject.AddComponent<CanvasGroup>(),
            subtitle.gameObject.AddComponent<CanvasGroup>(),
            kuruma.gameObject.AddComponent<CanvasGroup>(),
            lime.gameObject.AddComponent<CanvasGroup>(),
            hint.gameObject.AddComponent<CanvasGroup>());

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static Button CreateModeButton(RectTransform parent, string name, float x, DpcTemplate template, string description)
    {
        Button button = CreateButton(parent, name, new Vector2(x, -70), new Vector2(440, 380), true);
        var root = (RectTransform)button.transform;

        // 組む形を小さく描いて、どちらのDPCか見分けられるようにする
        const float cellSize = 26f;
        RectTransform shape = CreateRect(root, "Shape", Center, new Vector2(0, 60), Vector2.zero);
        foreach (Vector2Int cell in template.StackCells)
        {
            var position = new Vector2((cell.x - (Field.WIDTH - 1) / 2f) * cellSize, (cell.y - 2f) * cellSize);
            Image image = CreateImage(shape, "Cell", null, AccentColor, Center, position, Vector2.one * (cellSize - 2f));
            image.raycastTarget = false;
        }

        CreateText(root, "Name", template.Name, _boldFont, 44, TextColor,
            Center, new Vector2(0, -75), new Vector2(400, 60), TextAlignmentOptions.Center);
        CreateText(root, "Description", description, _mediumFont, 24, SubTextColor,
            Center, new Vector2(0, -130), new Vector2(400, 40), TextAlignmentOptions.Center);
        return button;
    }

    // ---- 練習 ----

    private static void BuildPractice()
    {
        Scene scene = EditorSceneManager.OpenScene(PracticeScenePath);
        LoadAssets();
        RectTransform canvas = PrepareScene(scene);
        var hud = canvas.gameObject.AddComponent<PracticeHud>();

        // 盤面の横（PracticeSceneDebugController の HoldCenter / NextCenter の真上）
        CreateText(canvas, "HoldLabel", "HOLD", _boldFont, 26, SubTextColor,
            Center, new Vector2(-491, 492), new Vector2(240, 40), TextAlignmentOptions.Center).characterSpacing = 6f;
        CreateText(canvas, "NextLabel", "NEXT", _boldFont, 26, SubTextColor,
            Center, new Vector2(442, 492), new Vector2(240, 40), TextAlignmentOptions.Center).characterSpacing = 6f;

        BuildProgress(canvas, hud);
        TMP_Text continuousOn = CreateText(canvas, "ContinuousOn", "連続モード ON（L で解除）", _mediumFont, 24, AccentColor,
            TopLeft, new Vector2(40, -800), new Vector2(330, 40), TextAlignmentOptions.Left);
        SetReference(hud, "_continuousOnText", continuousOn);

        BuildControls(canvas);
        BuildCallout(canvas, hud);
        BuildResult(canvas, hud);
        SceneFader fader = CreateFader(canvas);

        var controller = FindInScene<PracticeSceneDebugController>();
        SetReference(controller, "_hud", hud);
        SetReference(controller, "_fader", fader);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildProgress(RectTransform canvas, PracticeHud hud)
    {
        RectTransform root = CreateRect(canvas, "Progress", TopLeft, new Vector2(40, -270), new Vector2(300, 520));

        TMP_Text mode = CreateText(root, "Mode", "くるまDPC", _boldFont, 42, TextColor,
            TopLeft, Vector2.zero, new Vector2(300, 60), TextAlignmentOptions.Left);
        TMP_Text carry = CreateText(root, "Carry", "S 繰り越し", _mediumFont, 24, SubTextColor,
            TopLeft, new Vector2(0, -62), new Vector2(300, 40), TextAlignmentOptions.Left);

        RectTransform steps = CreateRect(root, "Steps", TopLeft, new Vector2(0, -140), new Vector2(300, 380));
        Image tsdDot = CreateStep(steps, "TSD", "TSD を打つ", 0, out TMP_Text tsdText);
        Image perfectClearDot = CreateStep(steps, "PerfectClear", "パフェを取る", -52, out TMP_Text perfectClearText);

        CreateText(steps, "RemainingLabel", "残りミノ", _mediumFont, 24, SubTextColor,
            TopLeft, new Vector2(0, -140), new Vector2(300, 40), TextAlignmentOptions.Left);
        TMP_Text remaining = CreateText(steps, "Remaining", "8", _boldFont, 112, TextColor,
            TopLeft, new Vector2(0, -170), new Vector2(160, 140), TextAlignmentOptions.Left);

        SetReference(hud, "_modeText", mode);
        SetReference(hud, "_carryText", carry);
        SetReference(hud, "_progressRoot", steps.gameObject);
        SetReference(hud, "_tsdDot", tsdDot);
        SetReference(hud, "_tsdText", tsdText);
        SetReference(hud, "_perfectClearDot", perfectClearDot);
        SetReference(hud, "_perfectClearText", perfectClearText);
        SetReference(hud, "_remainingText", remaining);
    }

    private static Image CreateStep(RectTransform parent, string name, string label, float y, out TMP_Text text)
    {
        Image dot = CreateImage(parent, name + "Dot", _rounded, LineColor, TopLeft, new Vector2(2, y - 14), new Vector2(14, 14));
        dot.pixelsPerUnitMultiplier = CornerRadius / 7f; // 半径7の円にする
        dot.rectTransform.pivot = Center;
        dot.rectTransform.anchoredPosition = new Vector2(9, y - 21);
        text = CreateText(parent, name + "Text", label, _mediumFont, 28, SubTextColor,
            TopLeft, new Vector2(32, y), new Vector2(268, 42), TextAlignmentOptions.Left);
        return dot;
    }

    private static void BuildContinuousToggle(RectTransform parent, PracticeHud hud)
    {
        const float height = 40f;
        const float knobSize = 30f;

        // 文字の部分も押せるよう、行全体を透明な当たり判定にする
        Image row = CreateImage(parent, "ContinuousToggle", null, Color.clear,
            Center, new Vector2(-215, -188), new Vector2(240, height)); // 「次のツモ」の下に、左端をそろえて置く

        Image track = CreateImage(row.rectTransform, "Track", _rounded, LineColor,
            TopLeft, Vector2.zero, new Vector2(76, height));
        track.raycastTarget = false;
        CreateText(row.rectTransform, "Label", "連続モード", _mediumFont, 26, TextColor,
            TopLeft, new Vector2(92, 0), new Vector2(148, height), TextAlignmentOptions.Left);
        Image knob = CreateImage(track.rectTransform, "Knob", _rounded, TextColor,
            Center, new Vector2(-18, 0), Vector2.one * knobSize);
        knob.pixelsPerUnitMultiplier = CornerRadius / (knobSize / 2f);
        knob.raycastTarget = false;

        var toggle = row.gameObject.AddComponent<Toggle>();
        toggle.transition = Selectable.Transition.None;
        toggle.targetGraphic = row;
        toggle.navigation = new Navigation { mode = Navigation.Mode.None };
        toggle.isOn = false;

        var toggleSwitch = row.gameObject.AddComponent<ToggleSwitch>();
        SetReference(toggleSwitch, "_track", track);
        SetReference(toggleSwitch, "_knob", knob.rectTransform);
        var serialized = new SerializedObject(toggleSwitch);
        serialized.FindProperty("_knobOffset").floatValue = 18f;
        serialized.FindProperty("_offColor").colorValue = LineColor;
        serialized.FindProperty("_onColor").colorValue = AccentColor;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        SetReference(hud, "_continuousToggle", toggle);
    }

    private static void BuildControls(RectTransform canvas)
    {
        string[,] controls =
        {
            { "← →", "移動" },
            { "↓", "ソフトドロップ" },
            { "Space", "ハードドロップ" },
            { "X  ↑", "右回転" },
            { "Z", "左回転" },
            { "C  Shift", "ホールド" },
            { "", "" },
            { "R", "次のツモ" },
            { "T", "やり直す" },
            { "G", "お手本の表示" },
            { "L", "連続モード" },
            { "Esc", "タイトルへ" },
            { "", "" },
            { "1  2", "くるま / ライム" },
            { "3", "組み分け練習" },
            { "0", "自由プレイ" },
        };

        RectTransform root = CreateRect(canvas, "Controls", TopRight, new Vector2(-40, -270), new Vector2(300, 640));
        float y = 0f;
        for (int i = 0; i < controls.GetLength(0); i++)
        {
            if (controls[i, 0] == "")
            {
                y -= 20f;
                continue;
            }

            CreateText(root, "Key", controls[i, 0], _boldFont, 22, TextColor,
                TopLeft, new Vector2(0, y), new Vector2(105, 36), TextAlignmentOptions.Left);
            CreateText(root, "Action", controls[i, 1], _mediumFont, 22, SubTextColor,
                TopLeft, new Vector2(110, y), new Vector2(190, 36), TextAlignmentOptions.Left);
            y -= 40f;
        }
    }

    private static void BuildCallout(RectTransform canvas, PracticeHud hud)
    {
        TMP_Text text = CreateText(canvas, "Callout", "T-SPIN DOUBLE", _boldFont, 60, TextColor,
            Center, new Vector2(0, 150), new Vector2(800, 100), TextAlignmentOptions.Center);
        SetReference(hud, "_calloutText", text);
        SetReference(hud, "_calloutGroup", AddGroup(text.gameObject));
    }

    private static void BuildResult(RectTransform canvas, PracticeHud hud)
    {
        RectTransform root = CreateRect(canvas, "Result", Center, Vector2.zero, Vector2.zero);
        Stretch(root);
        var dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);

        Image card = CreateImage(root, "Card", _rounded, PanelColor, Center, Vector2.zero, new Vector2(760, 380));
        RectTransform cardRect = card.rectTransform;

        // カードは成功時だけ下に伸びるので、中身は上端を基準に置く
        RectTransform content = CreateRect(cardRect, "Content", new Vector2(0.5f, 1f), Vector2.zero, cardRect.sizeDelta);
        TMP_Text title = CreateText(content, "Title", "成功", _boldFont, 64, TextColor,
            Center, new Vector2(0, 105), new Vector2(700, 90), TextAlignmentOptions.Center);
        TMP_Text message = CreateText(content, "Message", "", _mediumFont, 26, SubTextColor,
            Center, new Vector2(0, 30), new Vector2(700, 60), TextAlignmentOptions.Center);

        Button next = CreateResultButton(content, "NextButton", "次のツモ", "R", -230);
        Button retry = CreateResultButton(content, "RetryButton", "やり直す", "T", 0);
        Button continueButton = CreateResultButton(content, "ContinueButton", "このまま続行", "F", 0);
        Button titleButton = CreateResultButton(content, "TitleButton", "タイトル", "Esc", 230);
        BuildContinuousToggle(content, hud);

        SetReference(hud, "_resultGroup", AddGroup(root.gameObject));
        SetReference(hud, "_resultCard", cardRect);
        SetReference(hud, "_resultTitleText", title);
        SetReference(hud, "_resultMessageText", message);
        SetReference(hud, "_nextButton", next);
        SetReference(hud, "_retryButton", retry);
        SetReference(hud, "_continueButton", continueButton);
        SetReference(hud, "_titleButton", titleButton);
    }

    private static Button CreateResultButton(RectTransform parent, string name, string label, string key, float x)
    {
        Button button = CreateButton(parent, name, new Vector2(x, -95), new Vector2(210, 100), false);

        // 練習中は矢印キーと Space をゲームの操作に使うので、キーでの選択移動は無効にする
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        CreateText((RectTransform)button.transform, "Label", label, _boldFont, 28, TextColor,
            Center, new Vector2(0, 14), new Vector2(200, 40), TextAlignmentOptions.Center);
        CreateText((RectTransform)button.transform, "Key", key, _mediumFont, 20, SubTextColor,
            Center, new Vector2(0, -24), new Vector2(200, 30), TextAlignmentOptions.Center);
        return button;
    }

    // ---- 部品 ----

    // 前回作った UI を消し、Canvas と EventSystem を用意する
    private static RectTransform PrepareScene(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "UI" || root.name == "EventSystem")
            {
                Object.DestroyImmediate(root);
            }
        }

        var camera = FindInScene<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = BackgroundColor;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasObject = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        // 盤面はカメラの高さに合わせて拡大されるので、UI も高さに合わせる
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        return (RectTransform)canvasObject.transform;
    }

    private static RectTransform CreateRect(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = parent.gameObject.layer;

        var rect = (RectTransform)gameObject.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
    }

    private static Image CreateImage(RectTransform parent, string name, Sprite sprite, Color color,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        var image = CreateRect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(RectTransform parent, string name, string content, TMP_FontAsset font, float size,
        Color color, Vector2 anchor, Vector2 position, Vector2 area, TextAlignmentOptions alignment)
    {
        var text = CreateRect(parent, name, anchor, position, area).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = content;
        return text;
    }

    // 外側の角丸を枠線、内側の角丸を面として重ねる
    private static Button CreateButton(RectTransform parent, string name, Vector2 position, Vector2 size, bool keepsSelection)
    {
        Image outline = CreateImage(parent, name, _rounded, LineColor, Center, position, size);
        Image fill = CreateImage(outline.rectTransform, "Fill", _rounded, PanelColor, Center, Vector2.zero, size - Vector2.one * 6f);
        fill.raycastTarget = false;

        var button = outline.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = outline;

        var animator = outline.gameObject.AddComponent<ButtonAnimator>();
        SetReference(animator, "_outline", outline);
        var serialized = new SerializedObject(animator);
        serialized.FindProperty("_normalColor").colorValue = LineColor;
        serialized.FindProperty("_selectedColor").colorValue = AccentColor;
        serialized.FindProperty("_keepsSelectionOnExit").boolValue = keepsSelection;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static void SetHorizontalNavigation(Button left, Button right)
    {
        left.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = right, selectOnLeft = right };
        right.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = left, selectOnLeft = left };
    }

    private static CanvasGroup AddGroup(GameObject target)
    {
        var group = target.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }

    // 最後に作って、すべての UI の手前に置く
    private static SceneFader CreateFader(RectTransform canvas)
    {
        Image image = CreateImage(canvas, "Fader", null, BackgroundColor, Center, Vector2.zero, Vector2.zero);
        Stretch(image.rectTransform);
        AddGroup(image.gameObject);
        return image.gameObject.AddComponent<SceneFader>();
    }

    private static T FindInScene<T>() where T : Component
    {
        var found = Object.FindFirstObjectByType<T>();
        if (found == null)
        {
            throw new System.InvalidOperationException($"シーンに {typeof(T).Name} がありません。");
        }

        return found;
    }

    private static void SetReference(Component target, string field, Object value)
    {
        SetReferences(target, field, new[] { value }, false);
    }

    private static void SetReferences(Component target, string field, params Object[] values)
    {
        SetReferences(target, field, values, true);
    }

    private static void SetReferences(Component target, string field, Object[] values, bool isArray)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null)
        {
            throw new System.InvalidOperationException($"{target.GetType().Name} に {field} がありません。");
        }

        if (isArray)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }
        else
        {
            property.objectReferenceValue = values[0];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
