using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Vertigo.Data;

namespace Vertigo.Content
{
    public sealed class AddressableIconProvider : IIconProvider, IDisposable
    {
        #region Fields

        private readonly Dictionary<RewardTypeSO, AsyncOperationHandle<Sprite>> _handles =
            new Dictionary<RewardTypeSO, AsyncOperationHandle<Sprite>>();

        private readonly Dictionary<RewardTypeSO, Sprite> _icons = new Dictionary<RewardTypeSO, Sprite>();

        #endregion

        #region Properties

        public bool HasFailed { get; private set; }

        #endregion

        #region Public Methods

        // Every load starts before the first wait, so the icons come in together instead of one after another.
        public IEnumerator LoadCoroutine(IEnumerable<RewardTypeSO> rewardTypes)
        {
            List<RewardTypeSO> loading = new List<RewardTypeSO>();
            foreach (RewardTypeSO rewardType in rewardTypes)
            {
                if (!_handles.ContainsKey(rewardType))
                {
                    _handles.Add(rewardType, Addressables.LoadAssetAsync<Sprite>(rewardType.Icon));
                    loading.Add(rewardType);
                }
            }

            foreach (RewardTypeSO rewardType in loading)
            {
                AsyncOperationHandle<Sprite> handle = _handles[rewardType];
                yield return handle;

                if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result)
                {
                    _icons.Add(rewardType, handle.Result);
                }
                else
                {
                    HasFailed = true;
                    Debug.LogError($"The icon of {rewardType.name} could not be loaded.", rewardType);
                }
            }
        }

        public Sprite GetIcon(RewardTypeSO rewardType)
        {
            if (!_icons.TryGetValue(rewardType, out Sprite icon))
            {
                throw new InvalidOperationException($"The icon of {rewardType.name} has not been loaded.");
            }

            return icon;
        }

        public void Dispose()
        {
            foreach (AsyncOperationHandle<Sprite> handle in _handles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            _handles.Clear();
            _icons.Clear();
        }

        #endregion
    }
}
