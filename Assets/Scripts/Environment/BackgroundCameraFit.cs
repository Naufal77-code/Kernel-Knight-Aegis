using UnityEngine;

namespace KernelKnight.Environment
{
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class BackgroundCameraFit : MonoBehaviour
    {
        [Header("Camera Fitting")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private bool autoFitToCamera = true;
        [SerializeField] private bool followCameraPosition = true;
        [SerializeField] private float paddingMultiplier = 1.02f;
        [SerializeField] private Vector2 positionOffset = Vector2.zero;
        [SerializeField] private float backgroundZ = 10f;

        private SpriteRenderer spriteRenderer;

        public void SetFollowAndFit(bool follow, bool autoFit)
        {
            followCameraPosition = follow;
            autoFitToCamera = autoFit;
        }

        private void OnEnable()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            UpdateBackgroundTransform();
        }

        private void LateUpdate()
        {
            UpdateBackgroundTransform();
        }

        public void UpdateBackgroundTransform()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (spriteRenderer == null || spriteRenderer.sprite == null)
            {
                return;
            }

            Camera cam = targetCamera != null ? targetCamera : (Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>());
            if (cam == null || !cam.orthographic)
            {
                return;
            }

            if (followCameraPosition)
            {
                Vector3 camPos = cam.transform.position;
                Vector3 targetPos = new Vector3(
                    camPos.x + positionOffset.x,
                    camPos.y + positionOffset.y,
                    backgroundZ
                );
                if (transform.position != targetPos)
                {
                    transform.position = targetPos;
                }
            }

            if (autoFitToCamera)
            {
                Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
                if (spriteSize.x > 0f && spriteSize.y > 0f)
                {
                    float camHeight = cam.orthographicSize * 2f;
                    float camWidth = camHeight * cam.aspect;
                    float scale = Mathf.Max(camWidth / spriteSize.x, camHeight / spriteSize.y) * paddingMultiplier;
                    Vector3 targetScale = new Vector3(scale, scale, 1f);
                    if (transform.localScale != targetScale)
                    {
                        transform.localScale = targetScale;
                    }
                }
            }
        }
    }
}
