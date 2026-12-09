#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Crea con un clic una ranura de cinemática lista para usar (Canvas, fondo negro, pantalla de video y aviso de saltar).
/// Menús: GameObject > UI > Cinemática de inicio / Cinemática de victoria.
/// La de inicio se conecta sola al CountdownManager y la de victoria al RaceHUD.
/// No necesita video: puedes crearlas hoy y poner el contenido cuando esté listo.
/// </summary>
public static class CinematicSlotBuilder
{
    [MenuItem("GameObject/UI/Cinemática de inicio", false, 20)]
    static void CreateIntro()
    {
        CinematicSlot slot = Build("Cinematica_Inicio");
        CountdownManager countdown = Object.FindFirstObjectByType<CountdownManager>();
        if (countdown != null)
        {
            Undo.RecordObject(countdown, "Conectar cinemática de inicio");
            countdown.intro = slot;
            EditorUtility.SetDirty(countdown);
        }
        else Debug.LogWarning("No encontré el CountdownManager: arrastra la cinemática al campo 'Intro'.");
    }

    [MenuItem("GameObject/UI/Cinemática de victoria", false, 21)]
    static void CreateVictory()
    {
        CinematicSlot slot = Build("Cinematica_Victoria");
        RaceHUD hud = Object.FindFirstObjectByType<RaceHUD>();
        if (hud != null)
        {
            SerializedObject so = new SerializedObject(hud);
            SerializedProperty p = so.FindProperty("victoryCinematic");
            if (p != null) { p.objectReferenceValue = slot; so.ApplyModifiedProperties(); }
        }
        else Debug.LogWarning("No encontré el RaceHUD: arrastra la cinemática al campo 'Victory Cinematic'.");
    }

    static CinematicSlot Build(string objectName)
    {
        // Canvas propio, por encima de todo.
        GameObject canvasGO = new GameObject(objectName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Crear " + objectName);
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Panel que se enciende al reproducir.
        GameObject root = new GameObject("Root", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        root.transform.SetParent(canvasGO.transform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = Color.black;
        root.SetActive(false);

        // Pantalla del video (16:9 centrada).
        GameObject screenGO = new GameObject("Pantalla", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        screenGO.transform.SetParent(root.transform, false);
        Stretch(screenGO.GetComponent<RectTransform>());
        RawImage raw = screenGO.GetComponent<RawImage>();
        raw.color = Color.white;
        AspectRatioFitter fitter = screenGO.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;

        // Aviso de saltar.
        GameObject hintGO = new GameObject("AvisoSaltar", typeof(RectTransform), typeof(TextMeshProUGUI));
        hintGO.transform.SetParent(root.transform, false);
        RectTransform hr = hintGO.GetComponent<RectTransform>();
        hr.anchorMin = hr.anchorMax = new Vector2(1f, 0f);
        hr.pivot = new Vector2(1f, 0f);
        hr.anchoredPosition = new Vector2(-40f, 30f);
        hr.sizeDelta = new Vector2(520f, 50f);
        TextMeshProUGUI hint = hintGO.GetComponent<TextMeshProUGUI>();
        hint.text = "ESPACIO para saltar";
        hint.fontSize = 30;
        hint.alignment = TextAlignmentOptions.Right;
        hint.color = new Color(1f, 1f, 1f, 0.7f);
        hint.raycastTarget = false;

        // Reproductor y script.
        VideoPlayer vp = canvasGO.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.renderMode = VideoRenderMode.APIOnly;
        CinematicSlot slot = canvasGO.AddComponent<CinematicSlot>();

        SerializedObject so = new SerializedObject(slot);
        so.FindProperty("root").objectReferenceValue = root;
        so.FindProperty("screen").objectReferenceValue = raw;
        so.FindProperty("videoPlayer").objectReferenceValue = vp;
        so.FindProperty("fadeGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
        so.FindProperty("skipHint").objectReferenceValue = hintGO;
        so.ApplyModifiedProperties();

        Selection.activeGameObject = canvasGO;
        Debug.Log($"{objectName} creada. Cuando tengas el video: copia el .mp4 a Assets/StreamingAssets y escribe su nombre en 'Streaming Assets File'.");
        return slot;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
#endif
