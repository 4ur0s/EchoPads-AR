using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace EchoPads
{
    internal enum PlacementStatus { Scanning, AimAtSurface, TooNearEdge, Ready, Unsupported }

    internal sealed class ArPlacementGuide
    {
        private const float HalfBoard = PadBoard.Width * Scale * 0.5f;
        private const float SafetyMargin = 0.01f;
        internal const float Scale = 0.14f;

        private readonly Camera camera;
        private readonly ARPlaneManager planes;
        private readonly ARRaycastManager raycasts;
        private readonly List<ARRaycastHit> hits = new();
        private readonly Transform preview;
        private readonly Material previewMaterial;

        internal ArPlacementGuide(Transform parent, Shader shader, Camera camera, ARPlaneManager planes,
            ARRaycastManager raycasts)
        {
            this.camera = camera;
            this.planes = planes;
            this.raycasts = raycasts;
            preview = new GameObject("AR placement preview").transform;
            preview.SetParent(parent, false);
            previewMaterial = new Material(shader);
            const float edge = HalfBoard;
            AddLine("Outline", true, new Vector3(-edge, 0, -edge), new Vector3(-edge, 0, edge),
                new Vector3(edge, 0, edge), new Vector3(edge, 0, -edge));
            AddLine("Across", false, Vector3.left * edge, Vector3.right * edge);
            AddLine("Along", false, Vector3.back * edge, Vector3.forward * edge);
            Hide();
        }

        internal Vector2 ScreenCenter => camera.pixelRect.center;

        internal PlacementStatus Update()
        {
            if (ARSession.state != ARSessionState.SessionTracking)
            {
                Hide();
                return ARSession.state == ARSessionState.Unsupported ? PlacementStatus.Unsupported : PlacementStatus.Scanning;
            }

            if (FindSurface(ScreenCenter, out var plane, out var pose, out bool fits))
            {
                preview.SetPositionAndRotation(pose.position + plane.transform.up * 0.008f, pose.rotation);
                previewMaterial.color = fits ? new Color32(112, 233, 255, 255) : new Color32(255, 177, 103, 255);
                if (!preview.gameObject.activeSelf)
                    preview.gameObject.SetActive(true);
                return fits ? PlacementStatus.Ready : PlacementStatus.TooNearEdge;
            }

            Hide();
            foreach (var tracked in planes.trackables)
            {
                if (Usable(tracked))
                    return PlacementStatus.AimAtSurface;
            }
            return PlacementStatus.Scanning;
        }

        internal bool FindSurface(Vector2 point, out ARPlane plane, out Pose pose, out bool fits)
        {
            plane = null;
            pose = default;
            fits = false;
            if (ARSession.state != ARSessionState.SessionTracking ||
                !raycasts.Raycast(point, hits, TrackableType.PlaneWithinPolygon))
                return false;

            foreach (var hit in hits)
            {
                var surface = planes.GetPlane(hit.trackableId);
                if (!Usable(surface))
                    continue;

                Transform origin = surface.transform;
                Vector3 up = origin.up;
                Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, up);
                if (forward.sqrMagnitude < 0.01f)
                    forward = Vector3.ProjectOnPlane(camera.transform.up, up);

                plane = surface;
                pose = new Pose(hit.pose.position, Quaternion.LookRotation(forward, up));
                var boundary = surface.boundary;
                if (boundary.IsCreated)
                {
                    const float radius = HalfBoard + SafetyMargin;
                    var center = Flatten(origin.InverseTransformPoint(pose.position));
                    var right = Flatten(origin.InverseTransformVector(pose.rotation * Vector3.right * radius));
                    var depth = Flatten(origin.InverseTransformVector(pose.rotation * Vector3.forward * radius));
                    fits = BoardFootprint.Fits(boundary.AsReadOnlySpan(), center, right, depth);
                }
                return true;
            }
            return false;
        }

        internal void Hide()
        {
            if (preview.gameObject.activeSelf)
                preview.gameObject.SetActive(false);
        }

        internal void Dispose() => Object.Destroy(previewMaterial);

        private static bool Usable(ARPlane plane) => plane && !plane.subsumedBy &&
            plane.alignment == PlaneAlignment.HorizontalUp && plane.trackingState == TrackingState.Tracking;

        private static Vector2 Flatten(Vector3 position) => new(position.x, position.z);

        private void AddLine(string name, bool loop, params Vector3[] points)
        {
            var line = new GameObject(name, typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(preview, false);
            line.sharedMaterial = previewMaterial;
            line.useWorldSpace = false;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.loop = loop;
            line.widthMultiplier = 0.004f;
            line.positionCount = points.Length;
            line.SetPositions(points);
        }
    }
}
