using UnityEngine;

public partial class CatAI
{
    private void ApplyCozyCatVisualPolish()
    {
        Shader rimShader = Shader.Find("CatCafe/CozyCatRimLit");
        if (rimShader != null)
        {
            Color rimCol = CatCafe.Gacha.CatRarityHelper.GetRarityColor(rarity);
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null) continue;
                    string shName = mat.shader != null ? mat.shader.name : string.Empty;
                    if (shName == "Standard" || shName == "Universal Render Pipeline/Lit")
                    {
                        Material upgraded = new Material(rimShader) { name = mat.name + "_CozyRim" };
                        if (mat.HasProperty("_MainTex") && upgraded.HasProperty("_BaseMap"))
                            upgraded.SetTexture("_BaseMap", mat.GetTexture("_MainTex"));
                        else if (mat.HasProperty("_BaseMap") && upgraded.HasProperty("_BaseMap"))
                            upgraded.SetTexture("_BaseMap", mat.GetTexture("_BaseMap"));
                        if (mat.HasProperty("_Color") && upgraded.HasProperty("_BaseColor"))
                            upgraded.SetColor("_BaseColor", mat.GetColor("_Color"));
                        else if (mat.HasProperty("_BaseColor") && upgraded.HasProperty("_BaseColor"))
                            upgraded.SetColor("_BaseColor", mat.GetColor("_BaseColor"));
                        if (upgraded.HasProperty("_RimColor"))
                            upgraded.SetColor("_RimColor", Color.Lerp(new Color(1f, 0.90f, 0.68f), rimCol, 0.45f));
                        mats[m] = upgraded;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }

    private void EnsureEmotionBubble()
    {
        if (GetComponentInChildren<CatEmotionBubble>() == null)
        {
            GameObject bubbleObj = new GameObject("CatEmotionBubble");
            bubbleObj.transform.SetParent(transform);
            bubbleObj.transform.localPosition = Vector3.up * 1.3f;
            bubbleObj.AddComponent<CatEmotionBubble>();
        }
    }
}
