using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.Overlays;
using UnityEngine.UIElements;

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
        defaultWidth = 300,
        minWidth = 260)]
    internal sealed class BoundsPivotOverlay : Overlay
    {
        private Button activateButton;
        private Vector3Field boundsPivotField;
        private Label messageLabel;
        private Vector3Field pivotPositionField;
        private IVisualElementScheduledItem refreshItem;
        private bool isRefreshing;

        public override void OnCreated()
        {
            collapsedIcon = BoundsPivotIcons.CurrentTexture;
            Selection.selectionChanged += Refresh;
            ToolManager.activeToolChanged += Refresh;
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.hierarchyChanged += Refresh;
        }

        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement();
            root.style.minWidth = 260;
            root.style.paddingLeft = 6;
            root.style.paddingRight = 6;
            root.style.paddingTop = 6;
            root.style.paddingBottom = 6;

            activateButton = new Button(ActivateTool)
            {
                text = "Activate Bounds Pivot"
            };
            activateButton.style.marginBottom = 5;
            root.Add(activateButton);

            boundsPivotField = new Vector3Field("Bounds Pivot")
            {
                isDelayed = true
            };
            boundsPivotField.RegisterValueChangedCallback(
                OnBoundsPivotChanged);
            root.Add(boundsPivotField);

            pivotPositionField = new Vector3Field("Pivot Position")
            {
                isDelayed = true
            };
            pivotPositionField.RegisterValueChangedCallback(
                OnPivotPositionChanged);
            root.Add(pivotPositionField);

            messageLabel = new Label();
            messageLabel.style.marginTop = 4;
            messageLabel.style.whiteSpace = WhiteSpace.Normal;
            root.Add(messageLabel);

            refreshItem = root.schedule.Execute(RefreshIfActive).Every(100);
            Refresh();
            return root;
        }

        public override void OnWillBeDestroyed()
        {
            refreshItem?.Pause();
            Selection.selectionChanged -= Refresh;
            ToolManager.activeToolChanged -= Refresh;
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.hierarchyChanged -= Refresh;
        }

        private static void ActivateTool()
        {
            ToolManager.SetActiveTool<BoundsPivotTool>();
        }

        private void OnBoundsPivotChanged(ChangeEvent<UnityEngine.Vector3> change)
        {
            if (isRefreshing ||
                !BoundsPivotController.TryGetTarget(
                    out var target,
                    out _))
            {
                return;
            }

            BoundsPivotController.SetBoundsPivot(target, change.newValue);
            Refresh();
        }

        private void OnPivotPositionChanged(
            ChangeEvent<UnityEngine.Vector3> change)
        {
            if (isRefreshing ||
                !BoundsPivotController.TryGetTarget(
                    out var target,
                    out _))
            {
                return;
            }

            BoundsPivotController.SetPivotPosition(target, change.newValue);
            Refresh();
        }

        private void Refresh()
        {
            if (boundsPivotField == null ||
                pivotPositionField == null ||
                messageLabel == null)
            {
                return;
            }

            isRefreshing = true;
            try
            {
                var toolIsActive =
                    ToolManager.activeToolType == typeof(BoundsPivotTool);
                var hasTarget = BoundsPivotController.TryGetTarget(
                    out var target,
                    out var unavailableReason);

                activateButton.style.display =
                    toolIsActive || !hasTarget
                        ? DisplayStyle.None
                        : DisplayStyle.Flex;
                boundsPivotField.SetEnabled(toolIsActive && hasTarget);
                pivotPositionField.SetEnabled(toolIsActive && hasTarget);

                if (!hasTarget)
                {
                    messageLabel.text = unavailableReason;
                    return;
                }

                boundsPivotField.SetValueWithoutNotify(target.BoundsPivot);
                pivotPositionField.label =
                    target.Transform.parent != null
                        ? "Pivot Position (Parent)"
                        : "Pivot Position (World)";
                pivotPositionField.SetValueWithoutNotify(
                    target.PivotPosition);

                if (!toolIsActive)
                {
                    messageLabel.text =
                        "Activate the tool to edit the pivot.";
                }
                else if (!target.HasPersistentPivot)
                {
                    messageLabel.text =
                        "The pivot works now, but it cannot be cached until the scene is saved.";
                }
                else
                {
                    messageLabel.text = string.Empty;
                }
            }
            finally
            {
                isRefreshing = false;
            }
        }

        private void RefreshIfActive()
        {
            if (ToolManager.activeToolType == typeof(BoundsPivotTool))
            {
                Refresh();
            }
        }
    }
}