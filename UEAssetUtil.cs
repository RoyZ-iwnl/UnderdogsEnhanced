using System;
using System.Linq;
using GHPC.Equipment.Optics;
using GHPC.Vehicle;
using Reticle;
using UnityEngine;
using VanillaAssetUtil.AssetUtil;

namespace UnderdogsEnhanced
{
    /// <summary>
    /// Thin wrapper around VanillaAssetUtil's AssetUtilApi.
    /// Asset lifetime (loading and release) is managed by VanillaAssetUtil's
    /// AssetPrefabReferenceDatabase; UE code should not call ReleaseAsset directly.
    /// </summary>
    internal static class UEAssetUtil
    {
        /// <summary>
        /// Load a vanilla vehicle prefab via VanillaAssetUtil.
        /// Pass temp=true (default) for donors that are only needed during scene
        /// initialisation; they will be released automatically at GameState.GameReady
        /// (lowest priority) once all modification passes are complete.
        /// Pass temp=false only for assets that must survive for the full scene lifetime.
        /// </summary>
        internal static Vehicle LoadVanillaVehicle(string name, bool temp = true)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            return AssetUtilApi.LoadVanillaVehicle(name, temp);
        }

        /// <summary>
        /// Load a vanilla vehicle and walk its hierarchy to pre-resolve components
        /// on the given probe paths. This avoids lazy-load hitches at first use.
        /// VanillaAssetUtil deduplicates by AssetReference identity, so calling this
        /// more than once for the same vehicle name is safe and cheap after the first
        /// load.
        /// </summary>
        internal static Vehicle PrewarmVanillaVehicle(string name, string[] probePaths = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            Vehicle vehicle = AssetUtilApi.LoadVanillaVehicle(name, temp: true);
            if (vehicle == null)
            {
#if DEBUG
                UnderdogsDebug.Log($"[Assets] Vanilla donor prewarm miss: {name}");
#endif
                return null;
            }

            try
            {
                Transform[] transforms = vehicle.GetComponentsInChildren<Transform>(true);
                UsableOptic[] optics = vehicle.GetComponentsInChildren<UsableOptic>(true);
                ReticleMesh[] meshes = vehicle.GetComponentsInChildren<ReticleMesh>(true);

                int resolvedProbes = 0;
                if (probePaths != null)
                {
                    for (int i = 0; i < probePaths.Length; i++)
                    {
                        string probePath = probePaths[i];
                        if (string.IsNullOrWhiteSpace(probePath))
                            continue;

                        Transform probe = vehicle.transform.Find(probePath);
                        if (probe == null)
                        {
                            probe = vehicle.GetComponentsInChildren<Transform>(true)
                                .FirstOrDefault(t => t != null && string.Equals(t.name, probePath, StringComparison.OrdinalIgnoreCase));
                        }

                        if (probe != null)
                        {
                            resolvedProbes++;
                            probe.GetComponents<Component>();
                            probe.GetComponentsInChildren<Component>(true);
                        }
                    }
                }

#if DEBUG
                UnderdogsDebug.Log(
                    $"[Assets] Prewarmed vanilla donor: {name} | " +
                    $"transforms={(transforms != null ? transforms.Length : 0)} " +
                    $"optics={(optics != null ? optics.Length : 0)} " +
                    $"reticles={(meshes != null ? meshes.Length : 0)} " +
                    $"probes={resolvedProbes}/{(probePaths != null ? probePaths.Length : 0)}");
#endif
            }
            catch (Exception ex)
            {
                MelonLoader.MelonLogger.Warning($"[Assets] Vanilla donor prewarm failed: {name} | {ex.Message}");
            }

            return vehicle;
        }

        /// <summary>
        /// Instantiate a copy of a source GameObject in the inactive state.
        /// The caller owns the clone and is responsible for destroying it.
        /// This helper does not interact with Addressables.
        /// </summary>
        internal static GameObject CloneInactive(GameObject source, string cloneName = null)
        {
            if (source == null) return null;

            bool wasActive = source.activeSelf;
            source.SetActive(false);
            GameObject clone = UnityEngine.Object.Instantiate(source);
            source.SetActive(wasActive);

            if (!string.IsNullOrEmpty(cloneName))
                clone.name = cloneName;

            return clone;
        }
    }
}
