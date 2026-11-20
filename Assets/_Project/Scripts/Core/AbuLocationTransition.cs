using System;
using System.Collections;
using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Discrete seated-friendly location changes; no continuous locomotion or door animation.</summary>
    public sealed class AbuLocationTransition : MonoBehaviour
    {
        public AbuSession session;
        public Transform welcomePoint;
        public Transform livingRoomPoint;
        public Transform frontYardPoint;
        public Transform outsideEntrancePoint;
        public Transform presentationRoot;
        public CanvasGroup fadeCanvas;
        [Min(.05f)] public float fadeSeconds = .22f;
        [Min(0)] public float livingRoomEyeHeight;
        [Min(0)] public float frontYardEyeHeight;
        [Min(0)] public float welcomeEyeHeight;
        public Vector3 livingRoomPresentationOffset;
        [Min(.1f)] public float livingRoomPresentationScale = 1f;
        public bool IsTransitioning { get; private set; }
        public int ArrivalCount { get; private set; }
        private bool capturedFloorOffset;
        private float normalFloorOffset;

        public void Travel(GamePhase phase, Action arrived)
        {
            if (IsTransitioning) return;
            Transform destination = phase == GamePhase.Menu ? welcomePoint
                : phase == GamePhase.PPE || phase == GamePhase.Inside ? livingRoomPoint
                : phase == GamePhase.Outside ? (outsideEntrancePoint != null ? outsideEntrancePoint : frontYardPoint)
                : phase == GamePhase.Waste ? frontYardPoint : null;
            if (destination == null) { arrived(); return; }
            var camera = session.player.Camera.transform;
            var horizontal = Vector3.ProjectOnPlane(camera.position - destination.position, Vector3.up);
            float yaw = Vector3.Angle(Vector3.ProjectOnPlane(camera.forward, Vector3.up), destination.forward);
            float floorDifference = Mathf.Abs(session.player.transform.position.y - destination.position.y);
            float targetHeight = EyeHeight(destination);
            float heightDifference = targetHeight > 0
                ? Mathf.Abs(camera.position.y - session.player.transform.position.y - targetHeight) : 0;
            if (horizontal.sqrMagnitude < .0001f && yaw < .1f && floorDifference < .01f && heightDifference < .01f)
            {
                PlacePresentation(destination);
                arrived();
                return;
            }
            IsTransitioning = true;
            StartCoroutine(Transition(destination, arrived));
        }

        private IEnumerator Transition(Transform destination, Action arrived)
        {
            try
            {
                yield return Fade(0, 1);
                foreach (var tool in session.GetComponentsInChildren<AbuTool>(true)) tool.ReturnHome();
                var origin = session.player;
                var controller = origin.GetComponent<CharacterController>();
                bool controllerEnabled = controller != null && controller.enabled;
                if (controllerEnabled) controller.enabled = false;
                try
                {
                    // Adjust the rig offset to the configured eye height, never the tracked camera pose.
                    var offset = origin.CameraFloorOffsetObject.transform;
                    if (!capturedFloorOffset) { normalFloorOffset = offset.localPosition.y; capturedFloorOffset = true; }
                    float targetEyeHeight = EyeHeight(destination);
                    if (targetEyeHeight > 0)
                    {
                        float currentHeight = Vector3.Dot(origin.Camera.transform.position - origin.transform.position, Vector3.up);
                        offset.position += Vector3.up * (targetEyeHeight - currentHeight);
                    }
                    else
                    {
                        var position = offset.localPosition; position.y = normalFloorOffset; offset.localPosition = position;
                    }
                    // The marker denotes the carpet surface. Compensate tracked horizontal head offset.
                    float eyeHeight = Vector3.Dot(origin.Camera.transform.position - origin.transform.position, Vector3.up);
                    origin.MatchOriginUpCameraForward(Vector3.up, destination.forward);
                    origin.MoveCameraToWorldLocation(destination.position + Vector3.up * eyeHeight);
                    if (controller != null)
                    {
                        controller.height = Mathf.Max(controller.radius * 2, eyeHeight - .02f);
                        var head = origin.transform.InverseTransformPoint(origin.Camera.transform.position);
                        controller.center = new Vector3(head.x, controller.height * .5f, head.z);
                    }
                }
                finally { if (controllerEnabled) controller.enabled = true; }
                foreach (var item in FindObjectsByType<AbuItem>(FindObjectsSortMode.None))
                    if (item.session == session) item.RefreshPlayerCollision();
                PlacePresentation(destination);
                Physics.SyncTransforms();
                ArrivalCount++;
                arrived();
                yield return Fade(1, 0);
            }
            finally
            {
                if (fadeCanvas != null) fadeCanvas.alpha = 0;
                IsTransitioning = false;
            }
        }

        private float EyeHeight(Transform destination)
        {
            if (destination == welcomePoint) return welcomeEyeHeight;
            if (destination == livingRoomPoint) return livingRoomEyeHeight;
            return destination == frontYardPoint || destination == outsideEntrancePoint ? frontYardEyeHeight : 0;
        }

        private void PlacePresentation(Transform destination)
        {
            if (presentationRoot != null)
            {
                bool living = destination == livingRoomPoint;
                presentationRoot.SetPositionAndRotation(destination.position + (living ? destination.rotation * livingRoomPresentationOffset : Vector3.zero), destination.rotation);
                presentationRoot.localScale = Vector3.one * (living ? livingRoomPresentationScale : 1f);
            }
            session.toolRack.transform.SetPositionAndRotation(destination.position, destination.rotation);
        }

        private IEnumerator Fade(float from, float to)
        {
            if (fadeCanvas == null) yield break;
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                fadeCanvas.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
                yield return null;
            }
            fadeCanvas.alpha = to;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (fadeCanvas != null) fadeCanvas.alpha = 0;
            IsTransitioning = false;
        }
    }
}
