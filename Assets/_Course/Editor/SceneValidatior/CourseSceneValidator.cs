using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Course.EditorTools
{
    public static class CourseSceneValidator
    {
        public static IReadOnlyList<ValidationIssue> Scan(
            out double durationMs)
        {
            var timer = Stopwatch.StartNew();
            var issues = new List<ValidationIssue>();
            Scene scene = SceneManager.GetActiveScene();

            if (!scene.IsValid() || !scene.isLoaded)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "Active scene is not loaded.", null));
            }
            else
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    ScanHierarchy(root, issues);
            }

            ScanItemDefinitions(issues);
            ScanNpcConfigs(issues);
            timer.Stop();
            durationMs = timer.Elapsed.TotalMilliseconds;
            return issues;
        }

        private static void ScanHierarchy(GameObject root,
            List<ValidationIssue> issues)
        {
            foreach (Transform node in
                root.GetComponentsInChildren<Transform>(true))
            {
                GameObject current = node.gameObject;
                int missing = GameObjectUtility
                    .GetMonoBehavioursWithMissingScriptCount(current);
                if (missing > 0)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        $"{current.name}: missing scripts = {missing}.",
                        current));
                }

                foreach (MonoBehaviour component in
                    current.GetComponents<MonoBehaviour>())
                {
                    if (component == null)
                        continue;

                    switch (component.GetType().Name)
                    {
                        case "GameSession":
                            CheckReference(component, "profile", issues);
                            break;
                        case "NpcNavigator":
                            CheckReference(component, "config", issues);
                            break;
                        case "ConfigurablePickup":
                            CheckPickup(component, issues);
                            break;
                    }
                }
            }
        }
        private static void CheckReference(MonoBehaviour component,
            string fieldName, List<ValidationIssue> issues)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property =
                serialized.FindProperty(fieldName);

            if (property == null)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    $"{component.GetType().Name}: field " +
                    $"'{fieldName}' was not found.", component));
                return;
            }

            if (property.propertyType !=
                SerializedPropertyType.ObjectReference)
                return;

            if (property.objectReferenceValue == null)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    $"{component.name}: '{fieldName}' is not assigned.",
                    component));
            }
        }
        private static void CheckPickup(MonoBehaviour component,
           List<ValidationIssue> issues)
        {
            CheckReference(component, "definition", issues);
            CheckReference(component, "session", issues);

            Collider collider = component.GetComponent<Collider>();
            if (collider == null)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    $"{component.name}: Collider is missing.", component));
                return;
            }

            if (!collider.isTrigger)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    $"{component.name}: Collider must be a trigger.",
                    collider,
                    () => EnableTrigger(collider)));
            }
        }

        private static void EnableTrigger(Collider collider)
        {
            if (collider == null)
                return;

            Undo.RecordObject(collider, "Enable Pickup Trigger");
            collider.isTrigger = true;
            EditorUtility.SetDirty(collider);
            EditorSceneManager.MarkSceneDirty(
                collider.gameObject.scene);
        }
        private static void ScanItemDefinitions(
            List<ValidationIssue> issues)
        {
            UnityEngine.Object[] assets = AssetDatabase
                .FindAssets("t:ItemDefinition",
                    new[] { "Assets/_Course/Data/Items" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadMainAssetAtPath)
                .Where(asset => asset != null)
                .ToArray();

            if (assets.Length == 0)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    "No ItemDefinition assets were found.", null));
                return;
            }

            var byId = new Dictionary<string,
                List<UnityEngine.Object>>();
            foreach (UnityEngine.Object asset in assets)
            {
                var serialized = new SerializedObject(asset);
                string id = serialized.FindProperty("id")?.stringValue;
                int score = serialized.FindProperty("scoreValue")?.intValue ?? 0;

                if (string.IsNullOrWhiteSpace(id))
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        $"{asset.name}: id is empty.", asset));
                if (score <= 0)
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        $"{asset.name}: scoreValue must be positive.",
                        asset));

                string key = id ?? string.Empty;
                if (!byId.TryGetValue(key, out var list))
                    byId[key] = list = new List<UnityEngine.Object>();
                list.Add(asset);
            }

            foreach (var pair in byId.Where(pair =>
                pair.Key.Length > 0 && pair.Value.Count > 1))
            {
                foreach (UnityEngine.Object asset in pair.Value)
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        $"Duplicate item id: '{pair.Key}'.", asset));
            }
        }
        private static void ScanNpcConfigs(
            List<ValidationIssue> issues)
        {
            foreach (string guid in AssetDatabase.FindAssets(
                "t:NpcConfig", new[] { "Assets/_Course/Data/NPC" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UnityEngine.Object asset =
                    AssetDatabase.LoadMainAssetAtPath(path);
                var serialized = new SerializedObject(asset);

                SerializedProperty patrolProperty =
                    serialized.FindProperty("patrolSpeed");
                SerializedProperty chaseProperty =
                    serialized.FindProperty("chaseSpeed");
                SerializedProperty detectProperty =
                    serialized.FindProperty("detectionDistance");
                SerializedProperty loseProperty =
                    serialized.FindProperty("loseDistance");

                if (patrolProperty == null || chaseProperty == null ||
                    detectProperty == null || loseProperty == null)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Warning,
                        $"{asset.name}: expected NPC fields were not found.",
                        asset));
                    continue;
                }

                float patrol = patrolProperty.floatValue;
                float chase = chaseProperty.floatValue;
                float detect = detectProperty.floatValue;
                float lose = loseProperty.floatValue;

                if (chase < patrol || lose <= detect)
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        $"{asset.name}: NPC invariants are invalid.",
                        asset));
            }
        }
    }
}