using UnityEngine;
using UnityEngine.UI;

namespace GriefHorror.Visuals
{
    /// <summary>
    /// Renders the camera into a small point-filtered RenderTexture and stretches it
    /// over the screen. Gives the chunky low-res retro look. Works in Built-in, URP and HDRP.
    /// Put this on the player's Camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class LowPolyRenderer : MonoBehaviour
    {
        [Header("Resolution")]
        [Tooltip("Vertical pixel count. 240 = very chunky, 270 = PS1-ish, 360 = soft retro.")]
        [SerializeField] private int targetHeight = 270;

        [Header("Fog")]
        [SerializeField] private bool applyFog = true;
        [SerializeField] private Color fogColor = new Color(0.07f, 0.08f, 0.1f);
        [SerializeField] private float fogDensity = 0.06f;
        [Tooltip("Also use the fog color as the sky/background so distant geometry fades into it.")]
        [SerializeField] private bool backgroundMatchesFog = true;

        [Header("Display")]
        [Tooltip("Canvas sort order of the full-screen image. Keep below your HUD canvases.")]
        [SerializeField] private int displaySortOrder = -100;

        private Camera _cam;
        private RenderTexture _rt;
        private GameObject _canvasGO;
        private RawImage _image;
        private int _lastScreenW, _lastScreenH;

        private void OnEnable()
        {
            _cam = GetComponent<Camera>();
            BuildDisplay();
            Rebuild();
            ApplyFog();
        }

        private void OnDisable()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
            if (_canvasGO != null) Destroy(_canvasGO);
        }

        private void Update()
        {
            // Rebuild if the window/resolution changes so the aspect ratio stays correct.
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
                Rebuild();
        }

        private void Rebuild()
        {
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;

            int h = Mathf.Max(32, targetHeight);
            int w = Mathf.Max(32, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));

            if (_rt != null) { _cam.targetTexture = null; _rt.Release(); Destroy(_rt); }

            _rt = new RenderTexture(w, h, 24)
            {
                name = "LowPolyRT",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false
            };
            _rt.Create();

            _cam.targetTexture = _rt;
            if (_image != null) _image.texture = _rt;
        }

        private void BuildDisplay()
        {
            _canvasGO = new GameObject("LowPolyDisplay");
            var canvas = _canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = displaySortOrder;

            var imgGO = new GameObject("Image");
            imgGO.transform.SetParent(_canvasGO.transform, false);

            _image = imgGO.AddComponent<RawImage>();
            _image.raycastTarget = false;

            var rect = _image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ApplyFog()
        {
            if (!applyFog) return;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            if (backgroundMatchesFog)
            {
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = fogColor;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!Application.isPlaying || _cam == null) return;
            Rebuild();
            ApplyFog();
        }
#endif
    }
}