using CatCafe.Animation;
using UnityEngine;

public partial class CatAI
{
    private bool hasIsMovingParam;
    private bool hasSpeedParam;
    private bool hasIsSleepingParam;
    private float eatClipDuration = 1f;
    private float greetClipDuration = 1f;

    private void CacheAnimatorCapabilities()
    {
        if (animator == null) return;
        if (animator.runtimeAnimatorController == null)
        {
            RuntimeAnimatorController catAc = Resources.Load<RuntimeAnimatorController>("Animations/Cat_GrandAnimator");
            if (catAc != null)
            {
                animator.runtimeAnimatorController = catAc;
            }
        }
        if (animator.runtimeAnimatorController == null) return;

        hasIsMovingParam = false;
        hasSpeedParam = false;
        hasIsSleepingParam = false;
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.nameHash == AnimatorHashContract.IsMoving && param.type == AnimatorControllerParameterType.Bool)
                hasIsMovingParam = true;
            else if (param.nameHash == AnimatorHashContract.Speed && param.type == AnimatorControllerParameterType.Float)
                hasSpeedParam = true;
            else if (param.nameHash == AnimatorHashContract.IsSleeping && param.type == AnimatorControllerParameterType.Bool)
                hasIsSleepingParam = true;
        }

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];
            if (clip == null || clip.length <= 0.05f) continue;
            if (clip.name.Contains("Eat")) eatClipDuration = clip.length;
            else if (clip.name.Contains("Greeting")) greetClipDuration = clip.length;
        }
    }

    private void UpdateLocomotionParams(bool isMoving, float speed)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (hasIsMovingParam) animator.SetBool(AnimatorHashContract.IsMoving, isMoving);
        if (hasSpeedParam) animator.SetFloat(AnimatorHashContract.Speed, isMoving ? speed : 0f);
        if (hasIsSleepingParam) animator.SetBool(AnimatorHashContract.IsSleeping, currentState == CatState.Sleeping);
    }

    private void PlayLocomotionAnimation(int fallbackStateHash)
    {
        if (hasIsMovingParam && hasSpeedParam) return;
        PlayAnimation(fallbackStateHash);
    }

    private bool HasState(int stateHash)
    {
        return animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, stateHash);
    }

    private void PlayAnimation(int stateHash)
    {
        if (HasState(stateHash))
        {
            if (hasIsSleepingParam)
            {
                bool enteringSleep = stateHash == HASH_SLEEP01 || stateHash == HASH_SLEEP03 || currentState == CatState.Sleeping;
                animator.SetBool(AnimatorHashContract.IsSleeping, enteringSleep);
            }
            animator.CrossFade(stateHash, 0.2f);
        }
    }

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
