using UnityEngine;

/// <summary>
/// Classe base para o objetos que guardam os parâmetros para geração procedural do terreno
/// </summary>
public class UpdatableData : ScriptableObject
{
    public event System.Action OnValuesUpdated;
    public bool autoUpdate;

#if UNITY_EDITOR

    protected virtual void OnValidate()
    {
        if (autoUpdate)
        {
            UnityEditor.EditorApplication.update += NotifyOfUpdatedValues;
        }
    }

    public void NotifyOfUpdatedValues()
    {
        UnityEditor.EditorApplication.update -= NotifyOfUpdatedValues;

        OnValuesUpdated?.Invoke();
    }

#endif
}
