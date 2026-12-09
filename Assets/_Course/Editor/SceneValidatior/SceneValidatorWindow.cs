using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Course.EditorTools
{
    public sealed class SceneValidatorWindow : EditorWindow
    {
        private IReadOnlyList<ValidationIssue> issues =
            Array.Empty<ValidationIssue>();
        private Vector2 scroll;
        private double durationMs;

        [MenuItem("Tools/Course/Scene Validator")]
        private static void Open()
        {
            SceneValidatorWindow window =
                GetWindow<SceneValidatorWindow>();
            window.titleContent = new GUIContent("Scene Validator");
            window.minSize = new Vector2(480f, 320f);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Course Scene Validator",
                EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Scan Active Scene"))
                    Scan();
                using (new EditorGUI.DisabledScope(issues.Count == 0))
                {
                    if (GUILayout.Button("Save Report"))
                        SaveReport();
                }
            }

            DrawSummary();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (ValidationIssue issue in issues)
                DrawIssue(issue);
            EditorGUILayout.EndScrollView();
        }

        private void Scan()
        {
            issues = CourseSceneValidator.Scan(out durationMs);
            Repaint();
        }

        private void DrawSummary()
        {
            int errors = issues.Count(i =>
                i.Severity == ValidationSeverity.Error);
            int warnings = issues.Count(i =>
                i.Severity == ValidationSeverity.Warning);
            EditorGUILayout.LabelField(
                $"Errors: {errors}   Warnings: {warnings}   " +
                $"Time: {durationMs:F1} ms");
        }
        private void DrawIssue(ValidationIssue issue)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.HelpBox(issue.Message,
                ToMessageType(issue.Severity));

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                    issue.Context == null))
                {
                    if (GUILayout.Button("Select"))
                        SelectContext(issue.Context);
                }

                using (new EditorGUI.DisabledScope(!issue.CanFix))
                {
                    if (GUILayout.Button("Fix Safely"))
                    {
                        issue.Fix.Invoke();
                        Scan();
                        GUIUtility.ExitGUI();
                    }
                }
            }
            EditorGUILayout.EndVertical();
        }

        private static void SelectContext(UnityEngine.Object context)
        {
            Selection.activeObject = context;
            EditorGUIUtility.PingObject(context);
        }

        private static MessageType ToMessageType(
            ValidationSeverity severity)
        {
            return severity switch
            {
                ValidationSeverity.Error => MessageType.Error,
                ValidationSeverity.Warning => MessageType.Warning,
                _ => MessageType.Info
            };
        }
        private void SaveReport()
        {
            string path = EditorUtility.SaveFilePanel(
                "Save validation report", "",
                "scene-validation.txt", "txt");
            if (string.IsNullOrEmpty(path))
                return;

            var lines = new List<string>
            {
                $"Scene validation: {DateTime.Now:u}",
                $"Duration: {durationMs:F1} ms",
                $"Issues: {issues.Count}"
            };
            lines.AddRange(issues.Select(issue => issue.ToString()));
            File.WriteAllLines(path, lines);
        }
    }
}