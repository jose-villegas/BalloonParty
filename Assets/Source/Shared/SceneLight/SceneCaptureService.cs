using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BalloonParty.Shared.SceneLight
{
    /// <summary>Shared low-res scene capture, bound globally as <c>_SceneCaptureTex</c>.</summary>
    [RequireComponent(typeof(Camera))]
    public class SceneCaptureService : MonoBehaviour
    {
        private static readonly int CaptureTexId = Shader.PropertyToID("_SceneCaptureTex");

        [SerializeField] private Light2DSettings _settings;

        [Tooltip("Layers the capture renders. Consumers sampling the capture should exclude " +
                 "their own layer to avoid feedback.")]
        [SerializeField] private LayerMask _capturedLayers;

        [Header("Background")]
        [Tooltip("Clear to the main camera's own background color. Disable to author a " +
                 "specific fill instead — the main camera's backgroundColor is only what's " +
                 "actually visible when it clears with Solid Color; on Skybox (or any other) " +
                 "clear mode it isn't, and the capture would inherit whatever fallback that " +
                 "leaves behind.")]
        [SerializeField] private bool _matchMainCameraBackground = true;

        [Tooltip("Used when \"Match Main Camera Background\" is off.")]
        [SerializeField] private Color _backgroundColor = Color.black;

        private Camera _mainCamera;
        private Camera _captureCamera;
        private RenderTexture _texture;
        private int _consumers;
        private float _captureAccumulator;
        private bool _volumesFrozen;

        public RenderTexture CaptureTexture => _texture;

        // Bumped once per unique capture; consumers gate rebuild work on this instead of
        // re-deriving from their own cadence.
        public int ContentVersion { get; private set; }

        /// <summary>The share of the screen's resolution the capture starts from, before its downscale.</summary>
        public float ResolutionScale { get; set; } = 1f;

        /// <summary>How many times longer than its settings say it waits between captures.</summary>
        public float RefreshScale { get; set; } = 1f;

        /// <summary>Stops capturing; the last capture stays.</summary>
        public bool Paused { get; set; }

        private void Awake()
        {
            _mainCamera = GetComponent<Camera>();

            if (_capturedLayers.value == 0)
            {
                Debug.LogWarning("[SceneCapture] captured layers mask is empty — " +
                                 "consumers will sample nothing.", this);
            }

            if (_settings == null)
            {
                Debug.LogWarning("[SceneCapture] no light settings assigned. Disabling.", this);
                enabled = false;
                return;
            }

            CreateCaptureCamera();
        }

        private void LateUpdate()
        {
            // The capture camera renders during the render phase, i.e. after last frame's
            // LateUpdate — so "enabled" here (before this frame's toggle below) reflects last
            // frame's decision and its pixels are new as of now. Stamping at the start (rather
            // than alongside the render-trigger below) keeps the signal correct regardless of
            // LateUpdate ordering between this component and its consumers; worst case a
            // consumer sees a new version one frame late, the same staleness the smear already
            // tolerates when reading CaptureTexture.
            if (_captureCamera.enabled)
            {
                ContentVersion++;
            }

            // CaptureFrameInterval is authored as "every N frames at 60 fps"; reinterpreted
            // here as seconds so capture cadence (and the GI chain it feeds) doesn't scale with
            // display refresh — a 120 Hz panel would otherwise double this chain's GPU cost.
            // Unscaled so cadence keeps refreshing during pause/slow-mo, same as the old frame count did.
            // No more than two intervals are kept, so a pause or a long frame isn't followed by a run of
            // captures on every frame.
            var captureInterval = CaptureInterval();
            _captureAccumulator = Mathf.Min(_captureAccumulator + Time.unscaledDeltaTime, captureInterval * 2f);
            var shouldRender = !Paused && _consumers > 0 && _captureAccumulator >= captureInterval;

            if (shouldRender)
            {
                EnsureTexture();
                _captureCamera.orthographicSize = _mainCamera.orthographicSize;

                // Matched for every capture, as the main camera's background may change: the bounce light
                // measures against this clear colour, and an old one would tint an empty scene.
                ApplyBackgroundColor();
                _captureAccumulator -= captureInterval;

                FreezeVolumes();
            }

            _captureCamera.enabled = shouldRender;
        }

        private void OnDestroy()
        {
            ReleaseTexture();
        }

        /// <summary>Puts the capture <paramref name="share" /> (0 to 1) of the way to its next render, so effects that
        /// render on a timer can be spread over different frames.</summary>
        public void SetRenderPhase(float share)
        {
            _captureAccumulator = share * CaptureInterval();
        }

        public void Acquire()
        {
            _consumers++;
        }

        public void Release()
        {
            _consumers = Mathf.Max(0, _consumers - 1);
        }

        private void CreateCaptureCamera()
        {
            var go = new GameObject("SceneCaptureCamera");
            go.transform.SetParent(transform, false);

            _captureCamera = go.AddComponent<Camera>();
            _captureCamera.orthographic = true;
            _captureCamera.cullingMask = _capturedLayers;

            // Deterministic solid-color clear, regardless of the main camera's clear mode.
            _captureCamera.clearFlags = CameraClearFlags.SolidColor;
            ApplyBackgroundColor();

            // Lower depth renders before the main camera, so it's ready the same frame.
            _captureCamera.depth = _mainCamera.depth - 1f;
            _captureCamera.enabled = false;

            // The capture's alpha is the coverage mask, so it must stay an 8-bit ARGB render whatever the
            // pipeline's HDR setting. URP gives an offscreen camera its target's format today, but only "for
            // backward compatibility" (its own comment), so this doesn't lean on it.
            _captureCamera.allowHDR = false;

            // Runtime-created cameras carry no serialized URP data; GetUniversalAdditionalCameraData adds it.
            var cameraData = _captureCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
        }

        // Stops URP rebuilding the volume stack of a camera that post-processes nothing. The switch builds the stack
        // once, so it needs the volume manager, which isn't up yet in Awake: tried before each render until it is done.
        private void FreezeVolumes()
        {
            if (!_volumesFrozen && VolumeManager.instance.isInitialized)
            {
                _captureCamera.SetVolumeFrameworkUpdateMode(VolumeFrameworkUpdateMode.ViaScripting);
                _volumesFrozen = true;
            }
        }

        private void ApplyBackgroundColor()
        {
            var background = _matchMainCameraBackground ? _mainCamera.backgroundColor : _backgroundColor;

            // Alpha zeroed so it doubles as a sprite-coverage mask for ScreenSpaceLightService.
            background.a = 0f;
            _captureCamera.backgroundColor = background;
        }

        private float CaptureInterval()
        {
            return _settings.CaptureFrameInterval / 60f * RefreshScale;
        }

        private void EnsureTexture()
        {
            var downscale = Mathf.Max(2, _settings.CaptureDownscale);
            var width = Mathf.Max(1, (int)(Screen.width * ResolutionScale) / downscale);
            var height = Mathf.Max(1, (int)(Screen.height * ResolutionScale) / downscale);

            if (_texture != null && _texture.width == width && _texture.height == height)
            {
                return;
            }

            ReleaseTexture();

            // URP's RenderGraph rejects depthless camera output textures; 2D content never
            // samples the depth, but the attachment still has to exist.
            _texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "SceneCapture",
                filterMode = FilterMode.Bilinear,
                // Clamp, not the RenderTexture default (Repeat): the GI cone-march walks sample UVs
                // off the edge, and wrapping would fold the opposite side of the screen back in as a
                // seam. Matches the field RTs' convention.
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = true,
                // Auto, never a script-side GenerateMips(): that command can reach the gfx worker
                // outside the frame's command buffer and crashes Vulkan release builds (null
                // VkCommandBuffer in GenerateRenderSurfaceMips). Costs nothing extra — the capture
                // camera only renders on cadence, so auto-mips fire at the same rate.
                autoGenerateMips = true
            };

            _captureCamera.targetTexture = _texture;
            Shader.SetGlobalTexture(CaptureTexId, _texture);
        }

        // The camera lets go of it first: Unity logs an error for releasing a camera's target.
        private void ReleaseTexture()
        {
            if (_texture == null)
            {
                return;
            }

            if (_captureCamera != null)
            {
                _captureCamera.targetTexture = null;
            }

            _texture.Release();
            CoreUtils.Destroy(_texture);
        }
    }
}
