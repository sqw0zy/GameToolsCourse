using TMPro;
using UnityEngine;

public sealed class BuildInformation : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    private void Awake()
    {
        if (label == null)
        {
            Debug.LogError("Build information label is not assigned.", this);
            enabled = false;
            return;
        }

        label.text =
            $"Version {Application.version}\n" +
            $"{Application.platform}\n" +
            $"Build {Application.buildGUID}";
    }
}