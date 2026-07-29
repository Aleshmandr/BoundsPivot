using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BoundsPivot.Editor
{
    internal static class BoundsPivotIcons
    {
        private const string Tooltip =
            "Bounds Pivot: transform the selected GameObject around a bounds-relative pivot";

        private static readonly Dictionary<string, Texture2D> Textures = new();
        private static readonly GUIContent ToolbarContent = new();

        internal static Texture2D CurrentTexture
        {
            get
            {
                var darkPrefix = EditorGUIUtility.isProSkin ? "d_" : string.Empty;
                var retinaSuffix =
                    EditorGUIUtility.pixelsPerPoint > 1f ? "@2x" : string.Empty;
                return LoadTexture($"{darkPrefix}BoundsPivotTool{retinaSuffix}.png");
            }
        }

        internal static GUIContent CurrentToolbarContent
        {
            get
            {
                ToolbarContent.image = CurrentTexture;
                ToolbarContent.tooltip = Tooltip;
                return ToolbarContent;
            }
        }

        private static Texture2D LoadTexture(string fileName)
        {
            if (Textures.TryGetValue(fileName, out var texture))
            {
                return texture;
            }

            var iconGuids = AssetDatabase.FindAssets("BoundsPivotTool t:Texture2D");
            foreach (var iconGuid in iconGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(iconGuid);
                if (Path.GetFileName(path) != fileName ||
                    !path.Replace('\\', '/').Contains("/Editor/Icons/"))
                {
                    continue;
                }

                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null)
                {
                    Textures[fileName] = texture;
                    return texture;
                }
            }

            return null;
        }
    }
}