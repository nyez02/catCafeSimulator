using System.Collections.Generic;
using UnityEngine;

public class FoodBowl : MonoBehaviour
{
    public static List<FoodBowl> AllBowls = new List<FoodBowl>();

    [Header("Bowl Settings")]
    public float maxFood = 100f;
    public float currentFood = 50f;
    public GameObject foodVisual; // Mesh thức ăn bên trong bát

    private void OnEnable()
    {
        if (!AllBowls.Contains(this))
        {
            AllBowls.Add(this);
        }
        UpdateVisual();
    }

    private void OnDisable()
    {
        AllBowls.Remove(this);
    }

    public bool HasFood()
    {
        return currentFood > 5f;
    }

    public void FillFood()
    {
        if (CatCafe.Multiplayer.CafeNetworkState.IsConnectedRemoteClient)
        {
            int idx = AllBowls.IndexOf(this);
            if (idx >= 0)
            {
                string actor = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Partner";
                CatCafe.Multiplayer.CafeNetworkState.Instance.RequestCoopRefillBowlRpc(idx, new Unity.Collections.FixedString64Bytes(actor));
                return;
            }
        }
        ServerForceFillFood();
    }

    public void ServerForceFillFood()
    {
        currentFood = maxFood;
        UpdateVisual();
        TutorialManager.Instance?.OnBowlRefilled();
    }

    public float Eat(float amount)
    {
        float eaten = Mathf.Min(currentFood, amount);
        currentFood -= eaten;
        UpdateVisual();
        return eaten;
    }

    private void UpdateVisual()
    {
        if (foodVisual != null)
        {
            foodVisual.SetActive(currentFood > 0f);
        }
    }

    public static FoodBowl GetNearestAvailableBowl(Vector3 position)
    {
        FoodBowl nearest = null;
        float minSqrDist = float.MaxValue;

        for (int i = 0; i < AllBowls.Count; i++)
        {
            FoodBowl bowl = AllBowls[i];
            if (bowl != null && bowl.HasFood())
            {
                float sqrDist = (position - bowl.transform.position).sqrMagnitude;
                if (sqrDist < minSqrDist)
                {
                    minSqrDist = sqrDist;
                    nearest = bowl;
                }
            }
        }
        return nearest;
    }
}
