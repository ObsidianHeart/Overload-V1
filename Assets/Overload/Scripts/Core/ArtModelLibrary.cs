using System;
using UnityEngine;

namespace Overload
{
    /// <summary>One modelled FBX from Assets/Art/Models plus the AnimatorController built from its clips.</summary>
    [Serializable]
    public class ArtModelEntry
    {
        public string id;
        public GameObject prefab;
        public RuntimeAnimatorController controller;
    }

    /// <summary>
    /// Runtime bridge between the gameplay scripts (which build everything at runtime) and the
    /// modelled FBX assets in Assets/Art/Models. The single asset lives in Resources so built
    /// players (including WebGL) pull the referenced models, materials and controllers in.
    /// </summary>
    public class ArtModelLibrary : ScriptableObject
    {
        public const string ResourcePath = "ArtModelLibrary";

        public ArtModelEntry[] models = new ArtModelEntry[0];

        public static ArtModelLibrary Load()
        {
            return Resources.Load<ArtModelLibrary>(ResourcePath);
        }

        public static ArtModelEntry Find(string id)
        {
            ArtModelLibrary library = Load();
            if (library == null || library.models == null || string.IsNullOrEmpty(id))
            {
                return null;
            }
            for (int i = 0; i < library.models.Length; i++)
            {
                ArtModelEntry entry = library.models[i];
                if (entry != null && entry.id == id)
                {
                    return entry;
                }
            }
            return null;
        }

        /// <summary>
        /// Instantiates a modelled FBX under parent (zero local transform) and hooks its clips to the
        /// controller stored in the library. Returns null when the model is not in the library.
        /// </summary>
        public static GameObject Spawn(string id, Transform parent, out Animator animator)
        {
            animator = null;
            ArtModelEntry entry = Find(id);
            if (entry == null || entry.prefab == null)
            {
                return null;
            }

            GameObject instance = Instantiate(entry.prefab, parent, false);
            instance.name = id;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            animator = instance.GetComponent<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }
            animator.runtimeAnimatorController = entry.controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;
            if (animator.runtimeAnimatorController != null && instance.activeInHierarchy)
            {
                animator.Rebind();
                animator.Update(0f);
            }
            ArtAnimationDriver driver = instance.GetComponent<ArtAnimationDriver>();
            if (driver == null)
            {
                driver = instance.AddComponent<ArtAnimationDriver>();
            }
            driver.Bind(animator);
            return instance;
        }

        /// <summary>Returns the ArtAnimationDriver bound to a spawned model (null for static models).</summary>
        public static ArtAnimationDriver DriverOf(GameObject instance)
        {
            return instance != null ? instance.GetComponent<ArtAnimationDriver>() : null;
        }

        public static Transform FindDeep(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == childName)
                {
                    return all[i];
                }
            }
            return null;
        }

        public static void SetLayer(GameObject root, int layer)
        {
            if (root == null)
            {
                return;
            }
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                all[i].gameObject.layer = layer;
            }
        }
    }
}
