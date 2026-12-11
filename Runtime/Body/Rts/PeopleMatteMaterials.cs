using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // The engine half of ANCIENT_PEOPLE_MATTE (the numbers are Core/PeopleMatte.cs): takes the sky's film and, for cloth and hair, the sun's lens off a Standard material.
    public static class PeopleMatteMaterials
    {
        static Shader specShader;

        // The cure for the Gamma space's 22 per cent reflection (Core/PeopleDull.cs, ANCIENT_PEOPLE_DULL): the same material on the Standard (Specular setup) shader, a specular colour of a few per cent and the
        // smoothness as one number (the packs' smoothness-in-alpha map belongs to the metal setup and is left unread: cloth has no metal). A shader that cannot be found leaves the material as it was.
        public static void Spec(Material m, float spec, float smooth)
        {
            if (m == null || !PeopleDull.On) return;
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null) return;          // (a scriptable pipeline, URP in Subura: the Standard shaders draw magenta there; the pipeline's own Lit material stays)
            if (specShader == null) specShader = Shader.Find(PeopleDull.ShaderName);
            if (specShader == null) return;
            m.shader = specShader;
            m.SetColor("_SpecColor", new Color(spec, spec, spec, 1f));
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        }

        // `specular`: keep the sun's highlight (skin keeps a small one; cloth and hair lose it). The sky's glossy reflection goes in both: it is the white veil at the silhouette.
        public static void Dull(Material m, bool specular = false)
        {
            if (m == null) return;
            if (m.HasProperty("_GlossyReflections")) m.SetFloat("_GlossyReflections", 0f);
            m.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            if (specular) return;
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        }
    }
}
