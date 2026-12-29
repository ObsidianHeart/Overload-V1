using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Overload
{
    /// <summary>
    /// First-person viewmodel: the PlayerFP FBX (right arm, wrench, left arm) drawn by its own
    /// overlay camera on the "Viewmodel" layer with the spec's 60 degree FOV and 0.01 m near clip.
    /// The world camera keeps its 80 degree first-person FOV and excludes the viewmodel layer.
    /// </summary>
    public class PlayerViewmodel : MonoBehaviour
    {
        public const int ViewmodelLayer = 8;
        public const float FieldOfView = 60f;
        public const float NearClip = 0.01f;
        public const string ModelId = "PlayerFP";

        public ArtAnimationDriver Driver { get; private set; }
        public bool Ready { get; private set; }

        private Camera _worldCamera;
        private Camera _viewmodelCamera;
        private Transform _modelRoot;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _flashBlock;
        private bool _built;

        public static PlayerViewmodel Ensure(Camera worldCamera)
        {
            if (worldCamera == null)
            {
                return null;
            }
            PlayerViewmodel viewmodel = worldCamera.GetComponent<PlayerViewmodel>();
            if (viewmodel == null)
            {
                viewmodel = worldCamera.gameObject.AddComponent<PlayerViewmodel>();
            }
            viewmodel.Build(worldCamera);
            return viewmodel;
        }

        public void SetVisible(bool on, bool playDraw)
        {
            if (!_built)
            {
                return;
            }
            if (_viewmodelCamera != null && _viewmodelCamera.enabled != on)
            {
                _viewmodelCamera.enabled = on;
            }
            if (_modelRoot == null)
            {
                return;
            }
            if (_modelRoot.gameObject.activeSelf != on)
            {
                _modelRoot.gameObject.SetActive(on);
            }
            if (!on || Driver == null)
            {
                return;
            }
            if (on)
            {
                Driver.SetSpeed(1f);
                Driver.Invalidate();
                if (playDraw)
                {
                    Driver.PlayOneShot("fp_draw", 12f / 30f, 0f);
                }
                else
                {
                    Driver.PlayLoop("fp_idle", 0f);
                }
            }
        }

        public void ApplyFlash(bool on)
        {
            if (_renderers == null || !_built)
            {
                return;
            }
            if (_flashBlock == null)
            {
                _flashBlock = new MaterialPropertyBlock();
            }
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }
                if (on)
                {
                    _flashBlock.SetColor("_BaseColor", Color.white);
                    _flashBlock.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f, 1f));
                    r.SetPropertyBlock(_flashBlock);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }

        private void Build(Camera worldCamera)
        {
            if (_built)
            {
                return;
            }
            _built = true;
            _worldCamera = worldCamera;

            // The world camera never draws the viewmodel layer; only the overlay camera does.
            _worldCamera.cullingMask &= ~(1 << ViewmodelLayer);

            var cameraObject = new GameObject("Viewmodel Camera");
            cameraObject.transform.SetParent(_worldCamera.transform, false);
            cameraObject.transform.localPosition = Vector3.zero;
            cameraObject.transform.localRotation = Quaternion.identity;
            cameraObject.layer = ViewmodelLayer;
            _viewmodelCamera = cameraObject.AddComponent<Camera>();
            _viewmodelCamera.clearFlags = CameraClearFlags.Depth;
            _viewmodelCamera.cullingMask = 1 << ViewmodelLayer;
            _viewmodelCamera.depth = _worldCamera.depth + 1f;
            _viewmodelCamera.fieldOfView = FieldOfView;
            _viewmodelCamera.nearClipPlane = NearClip;
            _viewmodelCamera.farClipPlane = 10f;
            _viewmodelCamera.allowHDR = _worldCamera.allowHDR;
            _viewmodelCamera.allowMSAA = false;
            _viewmodelCamera.useOcclusionCulling = false;
            _viewmodelCamera.enabled = false;

            UniversalAdditionalCameraData worldData = _worldCamera.GetUniversalAdditionalCameraData();
            UniversalAdditionalCameraData viewmodelData = _viewmodelCamera.GetUniversalAdditionalCameraData();
            viewmodelData.renderType = CameraRenderType.Overlay;
            viewmodelData.renderPostProcessing = false;
            viewmodelData.antialiasing = AntialiasingMode.None;
            if (worldData != null)
            {
                worldData.cameraStack.Add(_viewmodelCamera);
            }

            var rootObject = new GameObject("Viewmodel Model");
            rootObject.layer = ViewmodelLayer;
            _modelRoot = rootObject.transform;
            _modelRoot.SetParent(cameraObject.transform, false);
            _modelRoot.localPosition = Vector3.zero;
            _modelRoot.localRotation = Quaternion.identity;

            Animator animator;
            GameObject model = ArtModelLibrary.Spawn(ModelId, _modelRoot, out animator);
            if (model != null)
            {
                ArtModelLibrary.SetLayer(model, ViewmodelLayer);
                Driver = ArtModelLibrary.DriverOf(model);
                _renderers = model.GetComponentsInChildren<Renderer>(true);
            }
            _modelRoot.gameObject.SetActive(false);
            Ready = model != null;
        }
    }
}
