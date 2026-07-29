using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace BoundsPivot.Editor
{
    [EditorTool("Bounds Pivot")]
    internal sealed class BoundsPivotTool : EditorTool
    {
        private static readonly Color BoundsColor =
            new(0.25f, 0.72f, 1f, 0.7f);

        private int undoGroup = -1;
        private int lastHotControl;
        private int dragTargetId;
        private Vector3? dragPivotLocal;

        public override GUIContent toolbarIcon =>
            BoundsPivotIcons.CurrentToolbarContent;

        public override bool IsAvailable() =>
            BoundsPivotController.TryGetTarget(out _, out _);

        public override void OnActivated()
        {
            SceneView.RepaintAll();
        }

        public override void OnWillBeDeactivated()
        {
            FinishUndoGroup();
            SceneView.RepaintAll();
        }

        public override void OnToolGUI(EditorWindow window)
        {
            if (window is not SceneView ||
                !BoundsPivotController.TryGetTarget(
                    out var pivotTarget,
                    out _))
            {
                FinishUndoGroup();
                return;
            }

            if (dragPivotLocal.HasValue &&
                dragTargetId != pivotTarget.Transform.GetInstanceID())
            {
                FinishUndoGroup();
            }

            DrawBounds(pivotTarget);

            var pivotLocal = dragPivotLocal ?? pivotTarget.PivotLocal;
            var pivotWorld = pivotTarget.Transform.TransformPoint(pivotLocal);
            var rotation = pivotTarget.Transform.rotation;
            var localScale = pivotTarget.Transform.localScale;

            EditorGUI.BeginChangeCheck();
            Handles.TransformHandle(
                ref pivotWorld,
                ref rotation,
                ref localScale);
            var changed = EditorGUI.EndChangeCheck();
            var currentHotControl = GUIUtility.hotControl;

            if (currentHotControl != 0 &&
                lastHotControl == 0 &&
                !dragPivotLocal.HasValue)
            {
                dragPivotLocal = pivotLocal;
                dragTargetId = pivotTarget.Transform.GetInstanceID();
            }

            if (changed)
            {
                BeginUndoGroup(currentHotControl);
                BoundsPivotController.ApplyHandle(
                    pivotTarget,
                    pivotLocal,
                    pivotWorld,
                    rotation,
                    localScale);
            }

            if (undoGroup >= 0 &&
                lastHotControl != 0 &&
                currentHotControl == 0)
            {
                FinishUndoGroup();
            }

            lastHotControl = currentHotControl;
        }

        private void OnDisable()
        {
            FinishUndoGroup();
        }

        private static void DrawBounds(in BoundsPivotTarget target)
        {
            using (new Handles.DrawingScope(
                       BoundsColor,
                       target.Transform.localToWorldMatrix))
            {
                Handles.DrawWireCube(
                    target.LocalBounds.center,
                    target.LocalBounds.size);
            }

            using (new Handles.DrawingScope(BoundsColor))
            {
                var markerSize =
                    HandleUtility.GetHandleSize(target.PivotWorld) * 0.045f;
                Handles.DotHandleCap(
                    0,
                    target.PivotWorld,
                    Quaternion.identity,
                    markerSize,
                    EventType.Repaint);
            }
        }

        private void BeginUndoGroup(int currentHotControl)
        {
            if (undoGroup >= 0 || currentHotControl == 0)
            {
                return;
            }

            Undo.IncrementCurrentGroup();
            undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Transform Around Bounds Pivot");
        }

        private void FinishUndoGroup()
        {
            if (undoGroup >= 0)
            {
                Undo.CollapseUndoOperations(undoGroup);
            }

            undoGroup = -1;
            lastHotControl = 0;
            dragTargetId = 0;
            dragPivotLocal = null;
        }
    }
}