using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BoundsPivot.Editor
{
    [InitializeOnLoad]
    [FilePath(CachePath, FilePathAttribute.Location.ProjectFolder)]
    internal sealed class BoundsPivotCache : ScriptableSingleton<BoundsPivotCache>
    {
        internal static readonly Vector3 DefaultPivot = new Vector3(0.5f, 0f, 0.5f);

        private const string CachePath = "Library/BoundsPivot/ObjectPivots.asset";
        private const double SaveDebounceSeconds = 0.5d;

        [SerializeField] private List<Entry> entries = new List<Entry>();

        [NonSerialized] private Dictionary<string, Vector3> pivotsByKey;

        [NonSerialized] private bool isDirty;

        [NonSerialized] private bool isFlushScheduled;

        [NonSerialized] private double flushDeadline;

        private static bool wasAccessed;

        static BoundsPivotCache()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Flush;
            EditorApplication.quitting += Flush;
        }

        internal static bool TryGetStableKey(GameObject gameObject, out string key)
        {
            key = string.Empty;
            if (gameObject == null)
            {
                return false;
            }

            GlobalObjectId globalObjectId = GlobalObjectId.GetGlobalObjectIdSlow(gameObject);
            if (globalObjectId.identifierType == 0 || globalObjectId.assetGUID.Empty())
            {
                return false;
            }

            key = globalObjectId.ToString();
            return true;
        }

        internal static Vector3 Get(GameObject gameObject, out bool isPersistent)
        {
            if (!TryGetStableKey(gameObject, out string key))
            {
                isPersistent = false;
                return DefaultPivot;
            }

            isPersistent = true;
            BoundsPivotCache cache = GetCache();
            return cache.pivotsByKey.TryGetValue(key, out Vector3 pivot) ? pivot : DefaultPivot;
        }

        internal static void Set(GameObject gameObject, Vector3 pivot)
        {
            if (!TryGetStableKey(gameObject, out string key))
            {
                return;
            }

            BoundsPivotCache cache = GetCache();
            if (cache.pivotsByKey.TryGetValue(key, out Vector3 currentPivot) && currentPivot.Equals(pivot))
            {
                return;
            }

            cache.pivotsByKey[key] = pivot;
            cache.MarkDirty();
        }

        internal static void Flush()
        {
            if (!wasAccessed)
            {
                return;
            }

            instance.FlushInternal();
        }

        private static BoundsPivotCache GetCache()
        {
            wasAccessed = true;
            BoundsPivotCache cache = instance;
            cache.EnsureInitialized();
            return cache;
        }

        private void EnsureInitialized()
        {
            if (pivotsByKey != null)
            {
                return;
            }

            pivotsByKey = new Dictionary<string, Vector3>(StringComparer.Ordinal);
            bool containsInvalidOrDuplicateEntries = false;

            if (entries == null)
            {
                entries = new List<Entry>();
                containsInvalidOrDuplicateEntries = true;
            }
            else
            {
                foreach (Entry entry in entries)
                {
                    if (string.IsNullOrEmpty(entry.Key))
                    {
                        containsInvalidOrDuplicateEntries = true;
                        continue;
                    }

                    if (pivotsByKey.ContainsKey(entry.Key))
                    {
                        containsInvalidOrDuplicateEntries = true;
                    }

                    // The last serialized entry wins when recovering a duplicated key.
                    pivotsByKey[entry.Key] = entry.Pivot;
                }
            }

            if (containsInvalidOrDuplicateEntries)
            {
                MarkDirty();
            }
        }

        private void MarkDirty()
        {
            isDirty = true;
            flushDeadline = EditorApplication.timeSinceStartup + SaveDebounceSeconds;

            if (isFlushScheduled)
            {
                return;
            }

            isFlushScheduled = true;
            EditorApplication.update += FlushWhenDue;
        }

        private static void FlushWhenDue()
        {
            if (!wasAccessed)
            {
                EditorApplication.update -= FlushWhenDue;
                return;
            }

            BoundsPivotCache cache = instance;
            if (!cache.isFlushScheduled)
            {
                EditorApplication.update -= FlushWhenDue;
                return;
            }

            if (EditorApplication.timeSinceStartup < cache.flushDeadline)
            {
                return;
            }

            cache.FlushInternal();
        }

        private void FlushInternal()
        {
            EnsureInitialized();
            CancelScheduledFlush();

            if (!isDirty)
            {
                return;
            }

            entries.Clear();
            List<string> sortedKeys = new List<string>(pivotsByKey.Keys);
            sortedKeys.Sort(StringComparer.Ordinal);

            foreach (string key in sortedKeys)
            {
                entries.Add(new Entry(key, pivotsByKey[key]));
            }

            Save(true);
            isDirty = false;
        }

        private void CancelScheduledFlush()
        {
            if (!isFlushScheduled)
            {
                return;
            }

            isFlushScheduled = false;
            EditorApplication.update -= FlushWhenDue;
        }

        [Serializable]
        private struct Entry
        {
            [SerializeField] private string key;

            [SerializeField] private Vector3 pivot;

            internal Entry(string key, Vector3 pivot)
            {
                this.key = key;
                this.pivot = pivot;
            }

            internal string Key => key;
            internal Vector3 Pivot => pivot;
        }
    }
}