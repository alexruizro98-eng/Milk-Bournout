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


    [MenuItem("GameObject/UI/Velocímetro", false, 12)]
    static void CreateSpeedometer()
    {
        Canvas canvas = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No hay ningún Canvas en la escena."); return; }
        StrollerController stroller = Object.FindFirstObjectByType<StrollerController>();

        RectTransform root = Rect("Speedometer", canvas.transform, new Vector2(240, 240));
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Crear velocímetro");
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 0f);
        root.anchoredPosition = new Vector2(-30, 30);

        Image face = root.gameObject.AddComponent<Image>();
        face.sprite = LoadSprite("Assets/Art/UI/gauge_face.png"); face.raycastTarget = false;

        RectTransform tick = FullRect("RequiredTick", root);
        Image tickImg = tick.gameObject.AddComponent<Image>();
        tickImg.sprite = LoadSprite("Assets/Art/UI/gauge_required.png"); tickImg.raycastTarget = false;
        tick.gameObject.SetActive(false);

        TMP_Text txt = Label("SpeedText", root, "0\n<size=60%>km/h</size>", 44, new Vector2(120, 90), Color.white);
        txt.rectTransform.anchoredPosition = new Vector2(0, -50);

        RectTransform needle = FullRect("Needle", root);
        Image needleImg = needle.gameObject.AddComponent<Image>();
        needleImg.sprite = LoadSprite("Assets/Art/UI/gauge_needle.png"); needleImg.raycastTarget = false;

        SpeedometerHUD hud = root.gameObject.AddComponent<SpeedometerHUD>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("controller").objectReferenceValue = stroller;
        so.FindProperty("needle").objectReferenceValue = needle;
        so.FindProperty("needleImage").objectReferenceValue = needleImg;
        so.FindProperty("requiredTick").objectReferenceValue = tick;
        so.FindProperty("requiredTickImage").objectReferenceValue = tickImg;
        so.FindProperty("speedText").objectReferenceValue = txt;
        so.ApplyModifiedProperties();
        Selection.activeGameObject = root.gameObject;
    }

    static RectTransform FullRect(string name, Transform parent)
    {
        RectTransform r = Rect(name, parent, Vector2.zero);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }


    [MenuItem("GameObject/UI/Velocímetro (con mi arte)", false, 13)]
    static void CreateSpeedometerFromArt()
    {
        Canvas canvas = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No hay ningún Canvas en la escena."); return; }

        Sprite fondo = FindSprite("fondo"), aguja = FindSprite("aguja"), marco = FindSprite("velocimetro");
        if (fondo == null || aguja == null)
        {
            Debug.LogError("No encontré los sprites 'fondo' y 'aguja' en Assets/UI/Velocimetro (¿están importados como Sprite?).");
            return;
        }

        StrollerController stroller = Object.FindFirstObjectByType<StrollerController>();

        // El dial mide como 'fondo', escalado para que su lado mayor sea 260 px.
        float k = 260f / Mathf.Max(fondo.rect.width, fondo.rect.height);
        Vector2 dial = fondo.rect.size * k;

        RectTransform root = Rect("Speedometer", canvas.transform, dial);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Crear velocímetro");
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 0f);
        root.anchoredPosition = new Vector2(-30, 30);

        Image fondoImg = root.gameObject.AddComponent<Image>();
        fondoImg.sprite = fondo; fondoImg.raycastTarget = false;

        TMP_Text txt = Label("SpeedText", root, "0\n<size=60%>km/h</size>", 40, new Vector2(dial.x * 0.5f, dial.y * 0.3f), Color.white);
        txt.rectTransform.anchoredPosition = new Vector2(0, -dial.y * 0.22f);

        // La aguja usa el pivote que tiene el sprite (Sprite Editor): ahí debe estar el eje de giro.
        RectTransform needle = Rect("Aguja", root, aguja.rect.size * k);
        needle.pivot = new Vector2(aguja.pivot.x / aguja.rect.width, aguja.pivot.y / aguja.rect.height);
        needle.anchoredPosition = Vector2.zero;
        Image needleImg = needle.gameObject.AddComponent<Image>();
        needleImg.sprite = aguja; needleImg.raycastTarget = false;

        if (marco != null)
        {
            RectTransform frame = Rect("Marco", root, marco.rect.size * k);
            Image fi = frame.gameObject.AddComponent<Image>();
            fi.sprite = marco; fi.raycastTarget = false;
            frame.gameObject.SetActive(false); // actívalo si 'Velocimetro' es un marco o adorno para poner encima
        }

        SpeedometerHUD hud = root.gameObject.AddComponent<SpeedometerHUD>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("controller").objectReferenceValue = stroller;
        so.FindProperty("needle").objectReferenceValue = needle;
        so.FindProperty("needleImage").objectReferenceValue = needleImg;
        so.FindProperty("speedText").objectReferenceValue = txt;
        so.FindProperty("usePreview").boolValue = true; // para calibrar enseguida
        so.ApplyModifiedProperties();
        Selection.activeGameObject = root.gameObject;
        Debug.Log("Velocímetro creado. Calibra: en el SpeedometerHUD mueve 'Preview T' y ajusta Zero Angle / Max Angle hasta que la aguja coincida con tu dial. Luego desmarca 'Use Preview'.");
    }

    static Sprite FindSprite(string nameLower)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/UI/Velocimetro" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant() == nameLower)
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        return null;
    }


    [MenuItem("GameObject/UI/Contador de bebés", false, 14)]
    static void CreateBabyCounter()
    {
        Canvas canvas = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No hay ningún Canvas en la escena."); return; }

        Sprite ui = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        RectTransform root = Rect("BabyCounter", canvas.transform, new Vector2(260, 64));
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Crear contador de bebés");
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(30, -30);
        Image bg = root.gameObject.AddComponent<Image>();
        bg.sprite = ui; bg.type = Image.Type.Sliced; bg.color = new Color(0.08f, 0.08f, 0.12f, 0.65f); bg.raycastTarget = false;

        TMP_Text txt = Label("Text", root, "BEBÉS 0/0", 34, new Vector2(250, 56), Color.white);

        BabyCounterHUD hud = root.gameObject.AddComponent<BabyCounterHUD>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("passengers").objectReferenceValue = Object.FindFirstObjectByType<StrollerPassengers>();
        so.FindProperty("race").objectReferenceValue = Object.FindFirstObjectByType<RaceManager>();
        so.FindProperty("counterText").objectReferenceValue = txt;
        so.ApplyModifiedProperties();
        Selection.activeGameObject = root.gameObject;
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