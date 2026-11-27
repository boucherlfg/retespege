using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Base class for all MonoBehaviours that need versioned serialized-data upgrades.
    ///
    /// New components start with an uninitialized sentinel version (-1). During serialization, the
    /// sentinel is converted to the latest version so freshly created components never run migrations.
    ///
    /// Existing serialized components are upgraded in OnAfterDeserialize(). If a component was
    /// serialized before this version field existed, the sentinel remains -1 and the upgrade uses a
    /// legacy baseline version 0.
    /// </summary>
    public abstract class VersionedMonoBehaviour : MonoBehaviour, ISerializationCallbackReceiver
    {
        // Temporary diagnostics for verifying versioned migration flow.
        private static bool EnableDebugLogs = false;

        /// <summary>
        /// Sentinel used when no serialized version exists yet.
        /// </summary>
        private const int UninitializedVersion = -1;

        [SerializeField]
        private int _version = UninitializedVersion;

        /// <summary>
        /// Upgrades serialized data from currentVersion to GetLatestVersion().
        /// Use monotonic checks:
        /// if (currentVersion &lt; 2) { ... }.
        /// </summary>
        protected virtual void OnUpgradeSerializedData(int currentVersion)
        {
        }

        /// <summary>
        /// Latest schema version for the component.
        /// Increase when adding a new migration step.
        /// </summary>
        protected virtual int GetLatestVersion()
        {
            return 1;
        }

        public virtual void OnBeforeSerialize()
        {
            // Fresh components were never deserialized, so they still have the sentinel value.
            // Persist them as latest to avoid unnecessary migrations.
            _version = GetLatestVersion();
        }

        public virtual void OnAfterDeserialize()
        {
            var deserializedVersion = _version;
            var currentVersion = _version < 0 ? 0 : _version;
            LogVersioning(
                $"OnAfterDeserialize: deserialized version {deserializedVersion}, upgrade baseline {currentVersion}, latest {GetLatestVersion()}.");

            OnUpgradeSerializedData(currentVersion);
            _version = GetLatestVersion();

            LogVersioning($"OnAfterDeserialize: upgrade complete, stored version {_version}.");
        }

        private void LogVersioning(string message)
        {
            if (!EnableDebugLogs)
            {
                return;
            }

            Debug.Log($"[VersionedMonoBehaviour] {GetType().Name}: {message}", this);
        }
    }
}