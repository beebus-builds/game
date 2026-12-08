using UnityEngine;

namespace FormulaRacer
{
    /// <summary>Built-in-pipeline post processing: bloom, ACES tonemap, grade, vignette, motion blur.</summary>
    [ExecuteInEditMode]
    public class RacePostFX : MonoBehaviour
    {
        public bool Enabled = true;
        [Range(0.5f, 2f)] public float Exposure = 1.05f;
        [Range(0f, 1f)] public float BloomIntensity = 0.45f;
        [Range(0f, 1f)] public float BloomBlurSize = 2.0f;
        [Range(0f, 1f)] public float Vignette = 0.22f;
        [Range(0f, 2f)] public float Saturation = 1.08f;
        [Range(0f, 2f)] public float Contrast = 1.06f;
        [Range(0f, 1f)] public float MotionBlur = 0.35f;

        private Material _material;
        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera != null) _camera.allowHDR = true;
            Shader shader = Shader.Find("FormulaRacer/RacePostFX");
            if (shader != null) _material = new Material(shader);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!Enabled || _material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            _material.SetFloat("_Exposure", Exposure);
            _material.SetFloat("_BloomIntensity", BloomIntensity);
            _material.SetFloat("_BloomBlurSize", BloomBlurSize);
            _material.SetFloat("_BloomThreshold", 0.9f);
            _material.SetFloat("_Saturation", Saturation);
            _material.SetFloat("_Contrast", Contrast);
            _material.SetFloat("_Vignette", Vignette);
            _material.SetFloat("_MotionBlur", MotionBlur);
            Graphics.Blit(source, destination, _material);
        }

        private void OnDestroy()
        {
            if (_material != null) Object.Destroy(_material);
        }
    }
}
