using UnityEngine;

namespace SummitRush
{
    /// <summary>Runs the bloom and tone-mapping pass over each rendered frame.</summary>
    [RequireComponent(typeof(Camera))]
    public class PostEffects : MonoBehaviour
    {
        private Material _material;

        private void Awake()
        {
            _material = new Material(Resources.Load<Shader>("Post"));
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Application.isMobilePlatform)
            {
                _material.SetTexture("_Bloom", Texture2D.blackTexture);
                Graphics.Blit(source, destination, _material, 2);
                return;
            }
            RenderTexture half = Temp(source, 2), quarter = Temp(source, 4), eighth = Temp(source, 8);
            Graphics.Blit(source, half, _material, 0);
            Graphics.Blit(half, quarter, _material, 1);
            Graphics.Blit(quarter, eighth, _material, 1);
            Graphics.Blit(eighth, quarter, _material, 1);
            _material.SetTexture("_Bloom", quarter);
            Graphics.Blit(source, destination, _material, 2);
            RenderTexture.ReleaseTemporary(half);
            RenderTexture.ReleaseTemporary(quarter);
            RenderTexture.ReleaseTemporary(eighth);
        }

        private static RenderTexture Temp(RenderTexture source, int divide)
        {
            return RenderTexture.GetTemporary(source.width / divide, source.height / divide, 0, source.format);
        }
    }
}
