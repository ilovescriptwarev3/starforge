// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.

using UnityEngine;

namespace Oculus.Platform
{
    public class CallbackRunner : MonoBehaviour
    {
        public bool IsPersistantBetweenSceneLoads = true;

        void Awake()
        {
            // FindFirstObjectByType is removed by the Unity 6.4+ EntityId migration
            // Replaced with FindAnyObjectByType as it should be singleton
            var existingCallbackRunner = FindAnyObjectByType<CallbackRunner>();
            if (existingCallbackRunner != this)
            {
                Debug.LogWarning("You only need one instance of CallbackRunner");
            }

            if (IsPersistantBetweenSceneLoads)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        void Update()
        {
            Callback.RunCallbacks();
        }

        void OnApplicationQuit()
        {
            Callback.OnApplicationQuit();
        }

    }

}
