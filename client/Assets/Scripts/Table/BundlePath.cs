using System;
using UnityEngine.AddressableAssets;

public struct BundlePath : IKeyEvaluator, IEquatable<BundlePath>
{
    public readonly string Key;

    public BundlePath(string key)
    {
        Key = key;
    }

    public BundlePath(string bundle, string path)
    {
        Key = $"{path}@{bundle}";
    }

    public override string ToString()
    {
        return Key;
    }

    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(Key);
    }

    public static BundlePath FromString(string input)
    {
        return new BundlePath(input);
    }

    object IKeyEvaluator.RuntimeKey => Key;
    bool IKeyEvaluator.RuntimeKeyIsValid() => IsValid();

    public bool Equals(BundlePath other)
    {
        return Key == other.Key;
    }

    public override bool Equals(object obj)
    {
        return obj is BundlePath other && Equals(other);
    }

    public override int GetHashCode()
    {
        return (Key != null ? Key.GetHashCode() : 0);
    }

    public BundlePath AppendPath(string suffix)
    {
        if (string.IsNullOrWhiteSpace(suffix))
        {
            return new BundlePath(Key);
        }

        var atIndex = Key.IndexOf('@');
        var path = Key.Remove(atIndex);
        var bundle = Key.Remove(0, atIndex);
        return new BundlePath($"{path}{suffix}{bundle}");
    }
}
