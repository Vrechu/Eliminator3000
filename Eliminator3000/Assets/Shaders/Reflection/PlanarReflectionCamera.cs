
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PlanarReflectionCamera : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera sourceCamera;

    [Header("Reflection Settings")]
    [SerializeField] private LayerMask reflectionLayers = ~0;
    [SerializeField, Range(0.25f, 1f)]
    private float resolutionScale = 0.5f;

    [SerializeField] private float clipPlaneOffset = 0.05f;

    [Header("Quality")]
    [SerializeField] private bool renderShadows = false;
    [SerializeField] private bool useHDR = true;

    private Camera reflectionCamera;
    private RenderTexture reflectionTexture;

    private static readonly int ReflectionTextureID =
        Shader.PropertyToID("_PlanarReflectionTexture");

    private bool previousInvertCulling;

    private void OnEnable()
    {
        if (sourceCamera == null)
            sourceCamera = Camera.main;

        CreateReflectionCamera();

        RenderPipelineManager.beginCameraRendering +=
            OnBeginCameraRendering;

        RenderPipelineManager.endCameraRendering +=
            OnEndCameraRendering;
    }

    private void LateUpdate()
    {
        if (sourceCamera == null || reflectionCamera == null)
            return;

        UpdateRenderTexture();
        UpdateReflectionCamera();
    }

    private void CreateReflectionCamera()
    {
        GameObject cameraObject =
            new GameObject("Planar Reflection Camera");

        cameraObject.hideFlags = HideFlags.DontSave;

        reflectionCamera = cameraObject.AddComponent<Camera>();

        reflectionCamera.enabled = true;

        var additionalData =
            reflectionCamera.GetUniversalAdditionalCameraData();

        additionalData.renderType = CameraRenderType.Base;
        additionalData.renderPostProcessing = false;
        additionalData.renderShadows = renderShadows;
        additionalData.requiresColorTexture = false;
        additionalData.requiresDepthTexture = false;
    }

    private void UpdateRenderTexture()
    {
        int width = Mathf.Max(
            128,
            Mathf.RoundToInt(sourceCamera.pixelWidth * resolutionScale)
        );

        int height = Mathf.Max(
            128,
            Mathf.RoundToInt(sourceCamera.pixelHeight * resolutionScale)
        );

        if (reflectionTexture != null &&
            reflectionTexture.width == width &&
            reflectionTexture.height == height)
        {
            return;
        }

        ReleaseRenderTexture();

        RenderTextureFormat format = useHDR
            ? RenderTextureFormat.DefaultHDR
            : RenderTextureFormat.Default;

        reflectionTexture = new RenderTexture(
            width,
            height,
            16,
            format
        );

        reflectionTexture.name = "RT_PlanarReflection_Runtime";
        reflectionTexture.filterMode = FilterMode.Bilinear;
        reflectionTexture.wrapMode = TextureWrapMode.Clamp;
        reflectionTexture.useMipMap = false;
        reflectionTexture.antiAliasing = 1;

        reflectionTexture.Create();

        reflectionCamera.targetTexture = reflectionTexture;

        Shader.SetGlobalTexture(
            ReflectionTextureID,
            reflectionTexture
        );
    }

    private void UpdateReflectionCamera()
    {
        // Copy the main camera's rendering settings.
        reflectionCamera.CopyFrom(sourceCamera);

        reflectionCamera.enabled = true;
        reflectionCamera.targetTexture = reflectionTexture;

        // Render before the main camera.
        reflectionCamera.depth = sourceCamera.depth - 1f;

        // Don't render the road itself.
        reflectionCamera.cullingMask =
            reflectionLayers.value &
            ~(1 << LayerMask.NameToLayer("ReflectionSurface"));

        reflectionCamera.useOcclusionCulling = false;
        reflectionCamera.allowMSAA = false;
        reflectionCamera.allowHDR = useHDR;

        var additionalData =
            reflectionCamera.GetUniversalAdditionalCameraData();

        additionalData.renderType = CameraRenderType.Base;
        additionalData.renderPostProcessing = false;
        additionalData.renderShadows = renderShadows;
        additionalData.requiresColorTexture = false;
        additionalData.requiresDepthTexture = false;

        // Get the reflection plane.
        Vector3 planePosition = transform.position;
        Vector3 planeNormal = transform.up.normalized;

        // Create the reflection matrix.
        Matrix4x4 reflectionMatrix =
            CalculateReflectionMatrix(
                planePosition,
                planeNormal
            );

        // Mirror the main camera's position.
        Vector3 reflectedPosition =
            reflectionMatrix.MultiplyPoint(
                sourceCamera.transform.position
            );

        reflectionCamera.transform.position = reflectedPosition;

        // Mirror the camera's orientation.
        Vector3 reflectedForward =
            reflectionMatrix.MultiplyVector(
                sourceCamera.transform.forward
            );

        Vector3 reflectedUp =
            reflectionMatrix.MultiplyVector(
                sourceCamera.transform.up
            );

        reflectionCamera.transform.rotation =
            Quaternion.LookRotation(
                reflectedForward,
                reflectedUp
            );

        // Set the mirrored view matrix.
        reflectionCamera.worldToCameraMatrix =
            sourceCamera.worldToCameraMatrix *
            reflectionMatrix;

        // Start with the main camera's projection.
        reflectionCamera.projectionMatrix =
            sourceCamera.projectionMatrix;

        // Clip geometry on the wrong side of the road.
        Vector3 clipPosition =
            planePosition + planeNormal * clipPlaneOffset;

        Matrix4x4 viewMatrix =
            reflectionCamera.worldToCameraMatrix;

        Vector3 cameraSpacePosition =
            viewMatrix.MultiplyPoint(clipPosition);

        Vector3 cameraSpaceNormal =
            viewMatrix.MultiplyVector(planeNormal).normalized;

        Vector4 clipPlane = new Vector4(
            cameraSpaceNormal.x,
            cameraSpaceNormal.y,
            cameraSpaceNormal.z,
            -Vector3.Dot(
                cameraSpacePosition,
                cameraSpaceNormal
            )
        );

        reflectionCamera.projectionMatrix =
            reflectionCamera.CalculateObliqueMatrix(clipPlane);

        reflectionCamera.cullingMatrix =
            reflectionCamera.projectionMatrix *
            reflectionCamera.worldToCameraMatrix;

        // Make sure the global texture is available.
        Shader.SetGlobalTexture(
            ReflectionTextureID,
            reflectionTexture
        );
    }

    private Matrix4x4 CalculateReflectionMatrix(
        Vector3 position,
        Vector3 normal)
    {
        float d = -Vector3.Dot(normal, position);

        Matrix4x4 matrix = Matrix4x4.identity;

        matrix.m00 = 1 - 2 * normal.x * normal.x;
        matrix.m01 = -2 * normal.x * normal.y;
        matrix.m02 = -2 * normal.x * normal.z;
        matrix.m03 = -2 * d * normal.x;

        matrix.m10 = -2 * normal.y * normal.x;
        matrix.m11 = 1 - 2 * normal.y * normal.y;
        matrix.m12 = -2 * normal.y * normal.z;
        matrix.m13 = -2 * d * normal.y;

        matrix.m20 = -2 * normal.z * normal.x;
        matrix.m21 = -2 * normal.z * normal.y;
        matrix.m22 = 1 - 2 * normal.z * normal.z;
        matrix.m23 = -2 * d * normal.z;

        return matrix;
    }

    private void OnBeginCameraRendering(
        ScriptableRenderContext context,
        Camera camera)
    {
        if (camera != reflectionCamera)
            return;

        previousInvertCulling = GL.invertCulling;
        GL.invertCulling = true;
    }

    private void OnEndCameraRendering(
        ScriptableRenderContext context,
        Camera camera)
    {
        if (camera != reflectionCamera)
            return;

        GL.invertCulling = previousInvertCulling;
    }

    private void ReleaseRenderTexture()
    {
        if (reflectionTexture == null)
            return;

        if (reflectionCamera != null)
            reflectionCamera.targetTexture = null;

        reflectionTexture.Release();
        Destroy(reflectionTexture);

        reflectionTexture = null;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -=
            OnBeginCameraRendering;

        RenderPipelineManager.endCameraRendering -=
            OnEndCameraRendering;

        GL.invertCulling = previousInvertCulling;

        if (reflectionCamera != null)
            Destroy(reflectionCamera.gameObject);

        reflectionCamera = null;

        ReleaseRenderTexture();

        Shader.SetGlobalTexture(
            ReflectionTextureID,
            null
        );
    }
}
