using UnityEngine;

[RequireComponent(typeof(Camera))]
public class SimplePostProcess : MonoBehaviour
{
    private Material _mat;

    private void OnEnable()
    {
        var shader = Shader.Find("Hidden/SimplePostProcess");
        if (shader != null)
            _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    private void OnDisable()  => Cleanup();
    private void OnDestroy()  => Cleanup();

    private void Cleanup()
    {
        if (_mat == null) return;
        DestroyImmediate(_mat);
        _mat = null;
    }

    private void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (_mat != null) Graphics.Blit(src, dst, _mat);
        else              Graphics.Blit(src, dst);
    }
}
