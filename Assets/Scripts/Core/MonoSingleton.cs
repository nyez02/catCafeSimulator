using UnityEngine;

namespace CatCafe.Core
{
    /// <summary>
    /// Base class for scene-scoped MonoBehaviour singletons.
    /// Eliminates duplicated Instance/Awake/OnDestroy boilerplate across managers and UI controllers.
    /// </summary>
    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
    {
        public static T Instance { get; protected set; }

        public static bool HasInstance => Instance != null;

        /// <summary>
        /// Override to true (or inherit <see cref="PersistentSingleton{T}"/>) to persist across scene loads.
        /// </summary>
        protected virtual bool IsPersistent => false;

        /// <summary>
        /// When true, a newly created duplicate destroys itself; when false, it replaces the existing reference.
        /// </summary>
        protected virtual bool DestroyDuplicate => true;

        /// <summary>
        /// When true, destroying a duplicate always deactivates and destroys the entire GameObject
        /// even if sibling MonoBehaviours exist (e.g. Network_System hosting NetworkManager + UnityTransport).
        /// When false (default), shared host GameObjects (e.g. MANAGERS, MainCamera) destroy only this duplicate component.
        /// </summary>
        protected virtual bool ForceDestroyWholeGameObject => false;

        protected virtual void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (DestroyDuplicate)
                {
                    if (ForceDestroyWholeGameObject || GetComponents<MonoBehaviour>().Length <= 1)
                    {
                        gameObject.SetActive(false);
                        Destroy(gameObject);
                    }
                    else
                    {
                        Destroy(this);
                    }
                    return;
                }
            }

            Instance = (T)this;

            if (IsPersistent && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            OnSingletonAwake();
        }

        protected virtual void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                OnSingletonDestroy();
            }
        }

        /// <summary>
        /// Hook called once on the surviving singleton instance during Awake.
        /// </summary>
        protected virtual void OnSingletonAwake() { }

        /// <summary>
        /// Hook called when the active singleton instance is destroyed.
        /// </summary>
        protected virtual void OnSingletonDestroy() { }
    }

    /// <summary>
    /// Base class for cross-scene persistent MonoBehaviour singletons (DontDestroyOnLoad).
    /// </summary>
    public abstract class PersistentSingleton<T> : MonoSingleton<T> where T : PersistentSingleton<T>
    {
        protected override bool IsPersistent => true;
    }
}
