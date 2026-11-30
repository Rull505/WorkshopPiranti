using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;

[InitializeOnLoad]
public static class EditorAutoRefresh
{
    private static Object lastSelection = null;
    private static int lastSelectionId = 0;

    static EditorAutoRefresh()
    {
        EditorApplication.update += Update;
        Selection.selectionChanged += OnSelectionChanged;
    }

    private static void OnSelectionChanged()
    {
        ActiveEditorTracker.sharedTracker.ForceRebuild();
        EditorApplication.RepaintHierarchyWindow();
        InternalEditorUtility.RepaintAllViews();
    }

    static void Update()
    {
        Object currentSelection = Selection.activeObject;

        if (lastSelectionId != 0 && EditorUtility.InstanceIDToObject(lastSelectionId) == null)
        {
            EditorApplication.DirtyHierarchyWindowSorting();
            EditorApplication.RepaintHierarchyWindow();
            lastSelectionId = 0;
            lastSelection = null;
        }

        if (currentSelection != lastSelection)
        {
            if (!Application.isPlaying)
            {
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveOpenScenes();
            }

            ActiveEditorTracker.sharedTracker.ForceRebuild();
            InternalEditorUtility.RepaintAllViews();

            lastSelection = currentSelection;
            lastSelectionId = currentSelection ? currentSelection.GetInstanceID() : 0;
        }
    }
}