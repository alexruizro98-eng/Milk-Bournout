#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Crea con un clic la HUD del turbo (biberón) y el aviso del loop dentro del Canvas.
/// Menú: GameObject > UI > HUD de turbo y loop.
/// Necesita Assets/Art/UI/bottle_back.png y bottle_milk.png.
/// </summary>
public static class TurboHudBuilder
{
    const string BackPath = "Assets/Art/UI/bottle_back.png";
    const string MilkPath = "Assets/Art/UI/bottle_milk.png";

    [MenuItem("GameObject/UI/HUD de turbo y loop", false, 11)]
    static void Create()
    {
        Canvas canvas = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No hay ningún Canvas en la escena."); return; }

        StrollerController stroller = Object.FindFirstObjectByType<StrollerController>();
        if (stroller == null) Debug.LogWarning("No encontré el StrollerController: arrástralo a los campos 'Controller'.");

        Sprite back = LoadSprite(BackPath), milk = LoadSprite(MilkPath);
        Sprite ui = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        BuildTurbo(canvas, stroller, back, milk, ui);
        BuildLoop(canvas, stroller, ui);
    }

    // ---------- biberón ----------
    static void BuildTurbo(Canvas canvas, StrollerController stroller, Sprite back, Sprite milk, Sprite ui)
    {
        RectTransform root = Rect("TurboHUD", canvas.transform, new Vector2(260, 220));
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Crear HUD de turbo");
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0, 24);

        RectTransform bottle = Rect("Bottle", root, new Vector2(64, 150));
        bottle.anchorMin = bottle.anchorMax = bottle.pivot = new Vector2(0f, 0.5f);
        bottle.anchoredPosition = new Vector2(30, 0);
        Image backImg = bottle.gameObject.AddComponent<Image>();
        backImg.sprite = back; backImg.raycastTarget = false;

        RectTransform milkRt = Rect("Milk", bottle, new Vector2(64, 150));
        milkRt.anchorMin = Vector2.zero; milkRt.anchorMax = Vector2.one; milkRt.offsetMin = milkRt.offsetMax = Vector2.zero;
        Image milkImg = milkRt.gameObject.AddComponent<Image>();
        milkImg.sprite = milk; milkImg.raycastTarget = false;
        milkImg.type = Image.Type.Filled;
        milkImg.fillMethod = Image.FillMethod.Vertical;
        milkImg.fillOrigin = (int)Image.OriginVertical.Bottom;
        milkImg.fillAmount = 1f;

        RectTransform key = Rect("KeyQ", root, new Vector2(64, 64));
        key.anchorMin = key.anchorMax = key.pivot = new Vector2(0f, 0.5f);
        key.anchoredPosition = new Vector2(120, 20);
        Image keyBg = key.gameObject.AddComponent<Image>();
        keyBg.sprite = ui; keyBg.type = Image.Type.Sliced; keyBg.raycastTarget = false;
        TMP_Text keyLabel = Label("Q", key, "Q", 40, new Vector2(64, 64), Color.black);

        TMP_Text seconds = Label("Seconds", root, "", 28, new Vector2(120, 36), Color.white);
        seconds.rectTransform.anchorMin = seconds.rectTransform.anchorMax = seconds.rectTransform.pivot = new Vector2(0f, 0.5f);
        seconds.rectTransform.anchoredPosition = new Vector2(150, -35);
        seconds.alignment = TextAlignmentOptions.Center;

        TurboHUD hud = root.gameObject.AddComponent<TurboHUD>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("controller").objectReferenceValue = stroller;
        so.FindProperty("milkFill").objectReferenceValue = milkImg;
        so.FindProperty("keyBadge").objectReferenceValue = key;
        so.FindProperty("keyBackground").objectReferenceValue = keyBg;
        so.FindProperty("secondsText").objectReferenceValue = seconds;
        so.ApplyModifiedProperties();
    }

    // ---------- aviso del loop ----------
    static void BuildLoop(Canvas canvas, StrollerController stroller, Sprite ui)
    {
        RectTransform root = Rect("LoopWarningHUD", canvas.transform, Vector2.zero);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Crear aviso de loop");
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;

        // Banner arriba.
        RectTransform banner = Rect("Banner", root, new Vector2(520, 96));
        banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(0.5f, 1f);
        banner.anchoredPosition = new Vector2(0, -90);
        Image bannerBg = banner.gameObject.AddComponent<Image>();
        bannerBg.sprite = ui; bannerBg.type = Image.Type.Sliced; bannerBg.raycastTarget = false;
        bannerBg.color = new Color(1f, 0.8f, 0.16f);
        TMP_Text title = Label("Title", banner, "¡LOOP en 40 m!", 44, new Vector2(500, 56), new Color(0.08f, 0.08f, 0.11f));
        title.rectTransform.anchoredPosition = new Vector2(0, 14);
        TMP_Text hint = Label("Hint", banner, "Busca la leche", 26, new Vector2(500, 34), new Color(0.08f, 0.08f, 0.11f));
        hint.rectTransform.anchoredPosition = new Vector2(0, -26);

        // Barra de velocidad a la derecha.
        RectTransform bar = Rect("SpeedBar", root, new Vector2(34, 300));
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(1f, 0.5f);
        bar.anchoredPosition = new Vector2(-40, 0);
        Image barBg = bar.gameObject.AddComponent<Image>();
        barBg.sprite = ui; barBg.type = Image.Type.Sliced; barBg.color = new Color(0.1f, 0.1f, 0.14f, 0.8f); barBg.raycastTarget = false;

        RectTransform fill = Rect("Fill", bar, Vector2.zero);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(1f, 0.5f); fill.offsetMin = new Vector2(4, 4); fill.offsetMax = new Vector2(-4, 0);
        Image fillImg = fill.gameObject.AddComponent<Image>(); fillImg.raycastTarget = false;

        RectTransform mark = Rect("RequiredMark", bar, Vector2.zero);
        mark.anchorMin = new Vector2(0f, 0.7f); mark.anchorMax = new Vector2(1f, 0.7f);
        mark.offsetMin = new Vector2(-12, -3); mark.offsetMax = new Vector2(12, 3);
        Image markImg = mark.gameObject.AddComponent<Image>(); markImg.color = new Color(1f, 0.48f, 0.5f); markImg.raycastTarget = false;

        TMP_Text vel = Label("VelLabel", bar, "VEL", 20, new Vector2(80, 26), Color.white);
        vel.rectTransform.anchorMin = vel.rectTransform.anchorMax = vel.rectTransform.pivot = new Vector2(0.5f, 0f);
        vel.rectTransform.anchoredPosition = new Vector2(0, -34);

        LoopWarningHUD hud = root.gameObject.AddComponent<LoopWarningHUD>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("controller").objectReferenceValue = stroller;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.FindProperty("speedFill").objectReferenceValue = fill;
        so.FindProperty("speedFillImage").objectReferenceValue = fillImg;
        so.FindProperty("requiredMark").objectReferenceValue = mark;
        so.FindProperty("requiredMarkImage").objectReferenceValue = markImg;
        so.ApplyModifiedProperties();

        Selection.activeGameObject = root.gameObject;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        return r;
    }

    static TMP_Text Label(string name, Transform parent, string text, float size, Vector2 rect, Color color)
    {
        RectTransform r = Rect(name, parent, rect);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center; t.color = color; t.raycastTarget = false;
        return t;
    }

    static Sprite LoadSprite(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Falta " + path); return null; }
        if (imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
