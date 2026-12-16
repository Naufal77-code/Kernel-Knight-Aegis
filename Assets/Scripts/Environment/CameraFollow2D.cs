using UnityEngine;
using KernelKnight.Player;

namespace KernelKnight.Environment
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.2f, -10f);

        [Header("Smooth Follow")]
        [SerializeField] private float smoothTime = 0.12f;
        [SerializeField] private float lookAheadX = 1.0f;
        [SerializeField] private float lookAheadSmoothTime = 0.2f;

        [Header("World Bounds")]
        [SerializeField] private bool useWorldBounds = true;
        [SerializeField] private Vector2 minBounds = new Vector2(-13.26f, -6.63f);
        [SerializeField] private Vector2 maxBounds = new Vector2(62.30f, 6.63f);

        [Header("Lower Chamber Extension (Seamless Vertical Drop)")]
        [SerializeField] private bool hasLowerChamber = false;
        [SerializeField] private float lowerChamberMinX = 80.20f;
        [SerializeField] private float lowerChamberMaxX = 132.04f;
        [SerializeField] private float lowerChamberMinY = -25.92f;
        [SerializeField] private float chasmDropMinX = 102.0f;
        [SerializeField] private float chasmDropMaxX = 109.5f;

        [Header("Stepped Multi-Height Room Profile (e.g. Post-Boss | Boss Arena | Corridor)")]
        [SerializeField] private bool useSteppedProfile = false;
        [SerializeField] private float steppedLeftMaxX = 21.166f;
        [SerializeField] private float steppedLeftMaxY = -4.726f;
        [SerializeField] private float steppedMidMaxX = 47.086f;
        [SerializeField] private float steppedRightMinY = -8.64f;

        private Camera cam;
        private PlayerController playerController;
        private Vector3 currentVelocity;
        private float currentLookAheadX;
        private float lookAheadVelocity;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            ResolveTarget();
        }

        private void Start()
        {
            ResolveTarget();
            SnapToTarget();
        }

        public void Configure(Transform followTarget, Vector2 worldMin, Vector2 worldMax, bool enableBounds = true)
        {
            target = followTarget;
            minBounds = worldMin;
            maxBounds = worldMax;
            useWorldBounds = enableBounds;
            hasLowerChamber = false;
            useSteppedProfile = false;
            if (target != null)
            {
                playerController = target.GetComponent<PlayerController>();
            }
        }

        public void ConfigureSteppedProfile(float leftRoomMaxX, float leftRoomMaxY, float midBossMaxX, float rightCorridorMinY)
        {
            useSteppedProfile = true;
            hasLowerChamber = false;
            steppedLeftMaxX = leftRoomMaxX;
            steppedLeftMaxY = leftRoomMaxY;
            steppedMidMaxX = midBossMaxX;
            steppedRightMinY = rightCorridorMinY;
        }

        public void ConfigureLowerChamber(float chamberMinX, float chamberMaxX, float chamberMinY, float dropMinX = 102.0f, float dropMaxX = 109.5f)
        {
            hasLowerChamber = true;
            lowerChamberMinX = chamberMinX;
            lowerChamberMaxX = chamberMaxX;
            lowerChamberMinY = chamberMinY;
            chasmDropMinX = dropMinX;
            chasmDropMaxX = dropMaxX;
        }

        public void SetWorldBounds(Vector2 worldMin, Vector2 worldMax)
        {
            minBounds = worldMin;
            maxBounds = worldMax;
            useWorldBounds = true;
        }

        private void ResolveTarget()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            if (target != null && playerController == null)
            {
                playerController = target.GetComponent<PlayerController>();
            }
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            if (cam == null) cam = GetComponent<Camera>();

            Vector3 desired = ComputeTargetPosition(0f);
            transform.position = ClampToWorldBounds(desired);
            currentVelocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                ResolveTarget();
                if (target == null) return;
            }

            if (cam == null) cam = GetComponent<Camera>();

            float targetLookAhead = 0f;
            if (playerController != null && lookAheadX > 0f)
            {
                targetLookAhead = playerController.FacingDirection * lookAheadX;
            }

            currentLookAheadX = Mathf.SmoothDamp(
                currentLookAheadX,
                targetLookAhead,
                ref lookAheadVelocity,
                lookAheadSmoothTime
            );

            Vector3 desiredPos = ComputeTargetPosition(currentLookAheadX);
            Vector3 clampedTarget = ClampToWorldBounds(desiredPos);

            Vector3 nextPos = Vector3.SmoothDamp(
                transform.position,
                clampedTarget,
                ref currentVelocity,
                smoothTime
            );

            nextPos.z = offset.z;
            transform.position = nextPos;
        }

        private Vector3 ComputeTargetPosition(float extraLookAheadX)
        {
            return new Vector3(
                target.position.x + offset.x + extraLookAheadX,
                target.position.y + offset.y,
                offset.z
            );
        }

        private Vector3 ClampToWorldBounds(Vector3 pos)
        {
            if (!useWorldBounds || cam == null || !cam.orthographic)
            {
                return pos;
            }

            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float upperMinX = minBounds.x + halfWidth;
            float upperMaxX = maxBounds.x - halfWidth;
            float upperMinY = minBounds.y + halfHeight;
            float upperMaxY = maxBounds.y - halfHeight;

            if (useSteppedProfile)
            {
                float bossLeftCamX = steppedLeftMaxX + halfWidth;
                float bossRightCamX = steppedMidMaxX - halfWidth;
                float leftMaxCamY = steppedLeftMaxY - halfHeight;
                float rightMinCamY = steppedRightMinY + halfHeight;

                bool inDeepLowerRegion = target != null &&
                                         target.position.x < steppedMidMaxX - 1.0f &&
                                         target.position.y < steppedRightMinY + 3.0f;
                bool inHighBossRegion = target != null &&
                                        target.position.x >= steppedLeftMaxX &&
                                        target.position.y > steppedLeftMaxY - 0.5f;

                float steppedMinX = inHighBossRegion ? Mathf.Max(upperMinX, bossLeftCamX) : upperMinX;
                float steppedMaxX = inDeepLowerRegion ? Mathf.Min(upperMaxX, bossRightCamX) : upperMaxX;

                if (steppedMinX <= steppedMaxX)
                {
                    pos.x = Mathf.Clamp(pos.x, steppedMinX, steppedMaxX);
                }
                else
                {
                    pos.x = (steppedLeftMaxX + steppedMidMaxX) * 0.5f;
                }

                // Bottom envelope: allow deep Y only when camera's right edge stays inside Boss Arena (<= steppedMidMaxX)
                float distRightOfBoss = Mathf.Max(0f, pos.x - bossRightCamX);
                float rightBlend = Mathf.Clamp01(distRightOfBoss / 2.5f);
                float steppedMinY = Mathf.Lerp(upperMinY, rightMinCamY, rightBlend);

                // Top envelope: clamp ceiling down to Post-Boss room ceiling whenever camera's left edge enters Post-Boss room (< steppedLeftMaxX)
                float distLeftIntoPost = Mathf.Max(0f, bossLeftCamX - pos.x);
                float leftBlend = Mathf.Clamp01(distLeftIntoPost / 2.5f);
                float steppedMaxY = Mathf.Lerp(upperMaxY, leftMaxCamY, leftBlend);

                pos.y = (steppedMinY <= steppedMaxY)
                    ? Mathf.Clamp(pos.y, steppedMinY, steppedMaxY)
                    : (steppedMinY + steppedMaxY) * 0.5f;

                pos.z = offset.z;
                return pos;
            }

            if (!hasLowerChamber)
            {
                pos.x = (upperMinX <= upperMaxX)
                    ? Mathf.Clamp(pos.x, upperMinX, upperMaxX)
                    : (minBounds.x + maxBounds.x) * 0.5f;

                pos.y = (upperMinY <= upperMaxY)
                    ? Mathf.Clamp(pos.y, upperMinY, upperMaxY)
                    : (minBounds.y + maxBounds.y) * 0.5f;

                pos.z = offset.z;
                return pos;
            }

            float lowerCamMinX = lowerChamberMinX + halfWidth;
            float lowerCamMaxX = lowerChamberMaxX - halfWidth;
            float lowerCamMinY = lowerChamberMinY + halfHeight;

            bool targetBelowUpperFloor = target != null && target.position.y < minBounds.y;
            bool cameraInLowerZone = transform.position.y < upperMinY - 1.0f;
            bool targetInChasmColumn = target != null &&
                                       target.position.x >= chasmDropMinX &&
                                       target.position.x <= chasmDropMaxX;
            bool targetDroppingIntoChasm = targetInChasmColumn && target.position.y < minBounds.y + 5.2f;

            // Clamp X: when Bit is in the lower chamber (or camera is below upper boundary), keep camera cleanly inside lower chamber walls
            float activeMinX = upperMinX;
            float activeMaxX = upperMaxX;
            if (targetBelowUpperFloor || cameraInLowerZone)
            {
                activeMinX = lowerCamMinX;
                activeMaxX = lowerCamMaxX;
            }

            pos.x = (activeMinX <= activeMaxX)
                ? Mathf.Clamp(pos.x, activeMinX, activeMaxX)
                : (lowerChamberMinX + lowerChamberMaxX) * 0.5f;

            // Only allow vertical extension below upperMinY when camera X is safely inside the lower chamber bounds (zero void bleed!)
            bool xInsideLowerBounds = pos.x >= lowerCamMinX - 0.001f && pos.x <= lowerCamMaxX + 0.001f;
            float lowerYBlend = 0f;
            if (xInsideLowerBounds)
            {
                if (targetBelowUpperFloor || cameraInLowerZone || targetDroppingIntoChasm)
                {
                    lowerYBlend = 1f;
                }
                else if (target != null)
                {
                    float distToChasm = 0f;
                    if (target.position.x < chasmDropMinX) distToChasm = chasmDropMinX - target.position.x;
                    else if (target.position.x > chasmDropMaxX) distToChasm = target.position.x - chasmDropMaxX;
                    lowerYBlend = Mathf.Clamp01(1f - (distToChasm / 4.0f));
                }
            }

            float activeMinY = Mathf.Lerp(upperMinY, lowerCamMinY, lowerYBlend);

            pos.y = (activeMinY <= upperMaxY)
                ? Mathf.Clamp(pos.y, activeMinY, upperMaxY)
                : (minBounds.y + maxBounds.y) * 0.5f;

            pos.z = offset.z;
            return pos;
        }

        private void OnDrawGizmosSelected()
        {
            if (!useWorldBounds) return;

            Gizmos.color = new Color(0.85f, 0.35f, 1f, 0.85f);
            Vector3 center = new Vector3(
                (minBounds.x + maxBounds.x) * 0.5f,
                (minBounds.y + maxBounds.y) * 0.5f,
                0f
            );
            Vector3 size = new Vector3(
                maxBounds.x - minBounds.x,
                maxBounds.y - minBounds.y,
                0.1f
            );
            Gizmos.DrawWireCube(center, size);

            if (hasLowerChamber)
            {
                Gizmos.color = new Color(0.25f, 0.9f, 1f, 0.85f);
                Vector3 lowerCenter = new Vector3(
                    (lowerChamberMinX + lowerChamberMaxX) * 0.5f,
                    (lowerChamberMinY + minBounds.y) * 0.5f,
                    0f
                );
                Vector3 lowerSize = new Vector3(
                    lowerChamberMaxX - lowerChamberMinX,
                    minBounds.y - lowerChamberMinY,
                    0.1f
                );
                Gizmos.DrawWireCube(lowerCenter, lowerSize);
            }
        }
    }
}
