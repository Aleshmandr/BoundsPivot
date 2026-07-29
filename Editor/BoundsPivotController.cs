using UnityEditor;
using UnityEngine;

namespace BoundsPivot.Editor
{
    internal readonly struct BoundsPivotTarget
    {
        internal BoundsPivotTarget(
            Transform transform,
            Bounds localBounds,
            Vector3 boundsPivot,
            bool hasPersistentPivot)
        {
            Transform = transform;
            LocalBounds = localBounds;
            BoundsPivot = boundsPivot;
            HasPersistentPivot = hasPersistentPivot;
        }

        internal Transform Transform { get; }

        internal Bounds LocalBounds { get; }

        internal Vector3 BoundsPivot { get; }

        internal bool HasPersistentPivot { get; }

        internal Vector3 PivotLocal =>
            LocalBounds.min + Vector3.Scale(LocalBounds.size, BoundsPivot);

        internal Vector3 PivotWorld => Transform.TransformPoint(PivotLocal);

        internal Vector3 PivotPosition
        {
            get
            {
                var parent = Transform.parent;
                return parent != null
                    ? parent.InverseTransformPoint(PivotWorld)
                    : PivotWorld;
            }
        }
    }

    internal static class BoundsPivotController
    {
        internal static Vector3 DefaultPivot => BoundsPivotCache.DefaultPivot;

        private static int transientObjectId;
        private static Vector3 transientPivot = DefaultPivot;

        internal static bool TryGetTarget(
            out BoundsPivotTarget target,
            out string unavailableReason)
        {
            target = default;

            var selectedTransforms = Selection.transforms;
            if (selectedTransforms.Length != 1 || Selection.activeTransform == null)
            {
                unavailableReason = "Select one GameObject.";
                return false;
            }

            var selected = Selection.activeTransform;
            if (EditorUtility.IsPersistent(selected) ||
                !selected.gameObject.scene.IsValid() ||
                !selected.gameObject.scene.isLoaded)
            {
                unavailableReason = "Select an editable GameObject in a scene or Prefab Stage.";
                return false;
            }

            if ((selected.hideFlags & HideFlags.NotEditable) != 0)
            {
                unavailableReason = "The selected GameObject is not editable.";
                return false;
            }

            if (!TryCalculateLocalBounds(selected, out var localBounds))
            {
                unavailableReason = "The selected hierarchy has no active Renderer.";
                return false;
            }

            var boundsPivot = BoundsPivotCache.Get(
                selected.gameObject,
                out var hasPersistentPivot);

            if (!hasPersistentPivot)
            {
                var instanceId = selected.gameObject.GetInstanceID();
                if (transientObjectId != instanceId)
                {
                    transientObjectId = instanceId;
                    transientPivot = DefaultPivot;
                }

                boundsPivot = transientPivot;
            }

            target = new BoundsPivotTarget(
                selected,
                localBounds,
                boundsPivot,
                hasPersistentPivot);
            unavailableReason = string.Empty;
            return true;
        }

        internal static void SetBoundsPivot(
            in BoundsPivotTarget target,
            Vector3 boundsPivot)
        {
            if (target.HasPersistentPivot)
            {
                BoundsPivotCache.Set(target.Transform.gameObject, boundsPivot);
            }
            else
            {
                transientObjectId = target.Transform.gameObject.GetInstanceID();
                transientPivot = boundsPivot;
            }

            SceneView.RepaintAll();
        }

        internal static void ApplyInspectorTransform(
            in BoundsPivotTarget target,
            Vector3 pivotLocal,
            Vector3 pivotPosition,
            Vector3 localEulerAngles,
            Vector3 localScale)
        {
            var transform = target.Transform;
            var parent = transform.parent;
            var desiredPivotWorld = parent != null
                ? parent.TransformPoint(pivotPosition)
                : pivotPosition;

            Undo.RecordObject(transform, "Transform Around Bounds Pivot");

            transform.localRotation = Quaternion.Euler(localEulerAngles);
            transform.localScale = localScale;
            CompensatePosition(
                transform,
                pivotLocal,
                desiredPivotWorld);
            RecordPrefabModification(transform);

            SceneView.RepaintAll();
        }

        internal static void ApplyHandle(
            in BoundsPivotTarget target,
            Vector3 pivotLocal,
            Vector3 desiredPivotWorld,
            Quaternion rotation,
            Vector3 localScale)
        {
            var transform = target.Transform;
            Undo.RecordObject(transform, "Transform Around Bounds Pivot");

            transform.rotation = rotation;
            transform.localScale = localScale;
            CompensatePosition(
                transform,
                pivotLocal,
                desiredPivotWorld);

            RecordPrefabModification(transform);
            SceneView.RepaintAll();
        }

        private static void CompensatePosition(
            Transform transform,
            Vector3 pivotLocal,
            Vector3 desiredPivotWorld)
        {
            transform.position +=
                desiredPivotWorld - transform.TransformPoint(pivotLocal);
        }

        private static bool TryCalculateLocalBounds(
            Transform selected,
            out Bounds localBounds)
        {
            localBounds = default;
            var hasBounds = false;
            var renderers = selected.GetComponentsInChildren<Renderer>(false);
            var worldToSelected = selected.worldToLocalMatrix;

            foreach (var renderer in renderers)
            {
                if (!renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var rendererBounds = renderer.localBounds;
                var rendererToSelected =
                    worldToSelected * renderer.localToWorldMatrix;
                var min = rendererBounds.min;
                var max = rendererBounds.max;

                for (var cornerIndex = 0; cornerIndex < 8; cornerIndex++)
                {
                    var corner = new Vector3(
                        (cornerIndex & 1) == 0 ? min.x : max.x,
                        (cornerIndex & 2) == 0 ? min.y : max.y,
                        (cornerIndex & 4) == 0 ? min.z : max.z);
                    var selectedLocalCorner =
                        rendererToSelected.MultiplyPoint3x4(corner);

                    if (hasBounds)
                    {
                        localBounds.Encapsulate(selectedLocalCorner);
                    }
                    else
                    {
                        localBounds = new Bounds(
                            selectedLocalCorner,
                            Vector3.zero);
                        hasBounds = true;
                    }
                }
            }

            return hasBounds;
        }

        private static void RecordPrefabModification(Transform transform)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(transform))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
            }
        }
    }
}