using UnityEngine;

public class VFXParticle : MonoBehaviour
{
    private Vector3  _velocity;
    private float    _lifetime;
    private float    _spawnTime;
    private Vector3  _startScale;
    private float    _gravity;
    private Color    _color;
    private Material _mat;

    public void Init(Vector3 velocity, float lifetime, Color color, float size, float gravity = 0f)
    {
        _velocity   = velocity;
        _lifetime   = lifetime;
        _spawnTime  = Time.time;
        _startScale = Vector3.one * size;
        _gravity    = gravity;
        _color      = color;

        transform.localScale = _startScale;

        _mat = GetComponent<Renderer>().material;

        // Enable alpha transparency on the Built-in Standard material
        _mat.SetFloat("_Mode", 3f);
        _mat.SetInt("_SrcBlend",  (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        _mat.SetInt("_DstBlend",  (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        _mat.SetInt("_ZWrite",    0);
        _mat.DisableKeyword("_ALPHATEST_ON");
        _mat.EnableKeyword("_ALPHABLEND_ON");
        _mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        _mat.renderQueue = 3000;

        _mat.SetFloat("_Smoothness", 0.20f);
        _mat.SetFloat("_Glossiness", 0.20f);
        _mat.color = new Color(color.r, color.g, color.b, 1f);
    }

    private void Update()
    {
        float t = (Time.time - _spawnTime) / _lifetime;
        if (t >= 1f) { Destroy(gameObject); return; }

        // Ease-out scale: cosine curve keeps particles large then dissolves quickly
        float scale = Mathf.Cos(t * Mathf.PI * 0.5f);
        transform.localScale = _startScale * scale;

        // Alpha fade: stays opaque then fades, squared for a smooth tail-off
        _mat.color = new Color(_color.r, _color.g, _color.b, 1f - t * t);

        _velocity.y -= _gravity * Time.deltaTime;
        transform.position += _velocity * Time.deltaTime;
    }
}
