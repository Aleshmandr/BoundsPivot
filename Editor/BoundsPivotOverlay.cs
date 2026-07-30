using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.Overlays;
using UnityEngine;

namespace BoundsPivot.Editor
{
    [Overlay(
        editorWindowType = typeof(SceneView),
        id = "BoundsPivot.Editor.Overlay",
        displayName = "Bounds Pivot",
        defaultDisplay = true,
        defaultDockZone = DockZone.LeftColumn,
        defaultDockPosition = DockPosition.Top,
        defaultLayout = Layout.Panel,
        defaultWidth = 360,
        minWidth = 320)]
    internal sealed class BoundsPivotOverlay : IMGUIOverlay, ITransientOverlay
    {
        private const float LabelWidth = 86f;
        private const float FieldWidth = 52f;
        private const float MinimumWidth = 320f;
        private const float DefaultWidth = 360f;
        private const float DisplayZeroThreshold = 0.0000001f;
        private const string UndoName = "Transform Around Bounds Pivot";

        private int undoGroup = -1;
        private int editControl;
        private int editTargetId;
        private bool editUsesHotControl;
        private Vector3 editPivotLocal;

        public bool visible => ToolManager.activeToolType == typeof(BoundsPivotTool);

        public override void OnCreated()
        {
            collapsedIcon = BoundsPivotIcons.CurrentTexture;
            minSize = new Vector2(MinimumWidth, 0f);
            defaultSize = new Vector2(DefaultWidth, 0f);
            if (size.x < MinimumWidth)
            {
                size = new Vector2(DefaultWidth, size.y);
            }

            Selection.selectionChanged += OnSelectionChanged;
            ToolManager.activeToolChanged += OnActiveToolChanged;
        }

        public override void OnWillBeDestroyed()
        {
            FinishUndoGroup();
            Selection.selectionChanged -= OnSelectionChanged;
            ToolManager.activeToolChanged -= OnActiveToolChanged;
        }

        public override void OnGUI()
        {
            if (!BoundsPivotController.TryGetTarget(out var target, out _))
            {
                FinishUndoGroup();
                return;
            }

            var targetId = target.Transform.GetInstanceID();
            var previousWideMode = EditorGUIUtility.wideMode;
            var previousLabelWidth = EditorGUIUtility.labelWidth;
            var previousFieldWidth = EditorGUIUtility.fieldWidth;

            try
            {
                EditorGUIUtility.wideMode = true;
                EditorGUIUtility.labelWidth = LabelWidth;
                EditorGUIUtility.fieldWidth = FieldWidth;

                EditorGUI.BeginChangeCheck();
                var boundsPivot = EditorGUI.Vector3Field(EditorGUILayout.GetControlRect(), "Bounds Pivot", target.BoundsPivot);
                if (EditorGUI.EndChangeCheck())
                {
                    BoundsPivotController.SetBoundsPivot(target, boundsPivot);
                    if (!BoundsPivotController.TryGetTarget(out target, out _))
                    {
                        return;
                    }
                }

                var localEulerAngles = TransformUtils.GetInspectorRotation(target.Transform);

                EditorGUI.BeginChangeCheck();
                var position = EditorGUI.Vector3Field(
                    EditorGUILayout.GetControlRect(),
                    "Position",
                    CleanDisplayValue(target.PivotPosition));
                var rotation = EditorGUI.Vector3Field(
                    EditorGUILayout.GetControlRect(),
                    "Rotation",
                    localEulerAngles);
                var scale = EditorGUI.Vector3Field(
                    EditorGUILayout.GetControlRect(),
                    "Scale",
                    target.Transform.localScale);
                var transformChanged = EditorGUI.EndChangeCheck();

                FinishUndoGroupIfControlChanged(targetId);
                if (transformChanged)
                {
                    ApplyTransformEdit(target, position, rotation, scale);
                }
            }
            finally
            {
                EditorGUIUtility.wideMode = previousWideMode;
                EditorGUIUtility.labelWidth = previousLabelWidth;
                EditorGUIUtility.fieldWidth = previousFieldWidth;
            }
        }

        private void ApplyTransformEdit(in BoundsPivotTarget target, Vector3 position, Vector3 rotation, Vector3 scale)
        {
            var hotControl = GUIUtility.hotControl;
            var usesHotControl = hotControl != 0;
            var control = usesHotControl ? hotControl : GUIUtility.keyboardControl;
            var pivotLocal = target.PivotLocal;

            if (control == 0)
            {
                Undo.IncrementCurrentGroup();
                var standaloneUndoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(UndoName);
                BoundsPivotController.ApplyInspectorTransform(target, pivotLocal, position, rotation, scale);
                Undo.CollapseUndoOperations(standaloneUndoGroup);
            }
            else
            {
                BeginUndoGroup(control, usesHotControl, target.Transform.GetInstanceID(), pivotLocal);
                BoundsPivotController.ApplyInspectorTransform(target, editPivotLocal, position, rotation, scale);
            }
        }

        private static Vector3 CleanDisplayValue(Vector3 value)
        {
            return new Vector3(CleanDisplayValue(value.x), CleanDisplayValue(value.y), CleanDisplayValue(value.z));
        }

        private static float CleanDisplayValue(float value)
        {
            return Mathf.Abs(value) < DisplayZeroThreshold ? 0f : value;
        }

        private void BeginUndoGroup(int control, bool usesHotControl, int targetId, Vector3 pivotLocal)
        {
            if (undoGroup >= 0)
            {
                return;
            }

            Undo.IncrementCurrentGroup();
            undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);

            editControl = control;
            editUsesHotControl = usesHotControl;
            editTargetId = targetId;
            editPivotLocal = pivotLocal;
        }

        private void FinishUndoGroupIfControlChanged(int targetId)
        {
            if (undoGroup < 0)
            {
                return;
            }

            var currentControl = editUsesHotControl ? GUIUtility.hotControl : GUIUtility.keyboardControl;
            if (currentControl != editControl || targetId != editTargetId)
            {
                FinishUndoGroup();
            }
        }

        private void FinishUndoGroup()
        {
            if (undoGroup >= 0)
            {
                Undo.CollapseUndoOperations(undoGroup);
            }

            undoGroup = -1;
            editControl = 0;
            editTargetId = 0;
            editUsesHotControl = false;
            editPivotLocal = default;
        }

        private void OnSelectionChanged()
        {
            FinishUndoGroup();
            SceneView.RepaintAll();
        }

        private void OnActiveToolChanged()
        {
            FinishUndoGroup();
            SceneView.RepaintAll();
        }
    }
}