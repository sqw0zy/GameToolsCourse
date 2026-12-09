using System.Linq;
using Course.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SceneValidatorTests
{
    [Test]
    public void Scan_PickupWithoutTrigger_ReturnsFixableWarning()
    {
        Scene previous = SceneManager.GetActiveScene();
        bool hasSavedPrevious = !string.IsNullOrEmpty(previous.path);

        // Если текущая сцена не сохранена на диске, открываем в режиме Single, иначе Additive
        NewSceneMode mode = hasSavedPrevious ? NewSceneMode.Additive : NewSceneMode.Single;
        Scene temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
        SceneManager.SetActiveScene(temporary);

        try
        {
            var pickupObject = new GameObject("InvalidPickup");
            SceneManager.MoveGameObjectToScene(pickupObject, temporary);
            SphereCollider collider = pickupObject.AddComponent<SphereCollider>();
            collider.isTrigger = false;
            pickupObject.AddComponent<ConfigurablePickup>();

            var issues = CourseSceneValidator.Scan(out _);
            ValidationIssue issue = issues.FirstOrDefault(item =>
                item.Context == collider && item.CanFix);

            Assert.That(issue, Is.Not.Null);
            Assert.That(issue.Severity, Is.EqualTo(ValidationSeverity.Warning));
        }
        finally
        {
            if (hasSavedPrevious)
            {
                EditorSceneManager.CloseScene(temporary, true);
                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }
    }

}