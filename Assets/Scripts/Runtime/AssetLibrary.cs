using UnityEngine;

namespace FormulaRacer
{
    /// <summary>
    /// Loads imported assets from Resources and builds PBR materials from CC0 textures.
    /// Everything degrades to the original procedural assets when a file is absent.
    /// </summary>
    public static class AssetLibrary
    {
        public static Texture2D Texture(string name)
        {
            return Resources.Load<Texture2D>("Textures/" + name);
        }

        public static GameObject Model(string name)
        {
            return Resources.Load<GameObject>("Models/" + name);
        }

        public static Texture Sky
        {
            get { return Resources.Load<Texture>("Textures/Sky"); }
        }

        public static bool HasImportedCar
        {
            get { return Model("FormulaCarBody") != null; }
        }

        /// <summary>Standard-shader material with albedo + normal map, with procedural fallbacks.</summary>
        public static Material PBR(string texBase, Color color, float metallic, float smoothness,
                                   float tilingU, float tilingV, float bumpScale = 1f)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            var m = new Material(shader);
            m.name = "Imported_" + texBase;
            m.color = color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);

            Texture2D albedo = Texture(texBase + "_Diffuse");
            if (albedo == null) albedo = Fallback(texBase);
            if (albedo != null)
            {
                albedo.wrapMode = TextureWrapMode.Repeat;
                m.mainTexture = albedo;
                m.mainTextureScale = new Vector2(tilingU, tilingV);
            }

            Texture2D normal = Texture(texBase + "_nor_gl");
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                normal.wrapMode = TextureWrapMode.Repeat;
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", new Vector2(tilingU, tilingV));
                m.SetFloat("_BumpScale", bumpScale);
            }
            return m;
        }

        /// <summary>Track-surface shader: asphalt with a wetness control for rain states.</summary>
        public static Material TrackSurface(float tilingU, float tilingV, float wetness = 0f, float normalScale = 1f)
        {
            Shader shader = Shader.Find("FormulaRacer/TrackSurface");
            if (shader == null) return PBR("Asphalt", Color.white, 0f, 0.12f, tilingU, tilingV, 1.15f);
            var m = new Material(shader);
            m.name = "TrackSurface";
            m.SetVector("_Tiling", new Vector4(tilingU, tilingV, 0f, 0f));
            Texture2D albedo = Texture("Asphalt_Diffuse");
            if (albedo != null)
            {
                albedo.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_MainTex", albedo);
            }
            Texture2D nor = Texture("Asphalt_nor_gl");
            if (nor != null)
            {
                nor.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_BumpMap", nor);
            }
            Texture2D rough = Texture("Asphalt_Rough");
            if (rough != null)
            {
                rough.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_GlossMap", rough);
            }
            m.SetFloat("_Wetness", wetness);
            m.SetFloat("_BumpScale", normalScale);
            return m;
        }

        /// <summary>Metallic car paint with clear-coat-style specular and metallic flake noise.</summary>
        public static Material CarPaint(Color color, float gloss = 0.85f, float metallic = 0.55f)
        {
            Shader shader = Shader.Find("FormulaRacer/CarPaint");
            if (shader == null)
            {
                Shader std = Shader.Find("Standard");
                var fallback = new Material(std);
                fallback.name = "CarPaintFallback";
                fallback.color = color;
                fallback.SetFloat("_Metallic", metallic);
                fallback.SetFloat("_Glossiness", gloss);
                return fallback;
            }
            var m = new Material(shader);
            m.name = "CarPaint";
            m.SetColor("_Color", color);
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        private static Texture2D Fallback(string texBase)
        {
            switch (texBase)
            {
                case "Asphalt": return TextureFactory.Asphalt();
                case "Gravel": return TextureFactory.Gravel();
                case "Grass": return TextureFactory.Grass();
                case "Concrete": return TextureFactory.Curb();
                default: return TextureFactory.White;
            }
        }
    }
}
