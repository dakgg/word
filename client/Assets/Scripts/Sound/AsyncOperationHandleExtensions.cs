using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class AsyncOperationHandleExtensions
{
    public static void ReleaseIfValid<T>(this ref AsyncOperationHandle<T> handle)
    {
        if (handle.IsValid())
        {
            Addressables.Release(handle);
        }

        handle = default;
    }

    public static AsyncOperationHandle<T> LoadAsync<T>(this ref AsyncOperationHandle<T> handle, string key)
    {
        handle.ReleaseIfValid();
        handle = Addressables.LoadAssetAsync<T>(key);
        return handle;
    }
}
