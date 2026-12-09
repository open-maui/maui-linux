// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading;
using FFImageLoading.Cache;
using FFImageLoading.Config;
using FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Work;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Cache;

/// <summary>
/// FFImageLoading's memory cache on Linux: decoded images by key, least recently used first
/// out, up to <see cref="IConfiguration.MaxMemoryCacheSize"/> bytes (a sixth of the memory
/// the process may use when it is 0, as FFImageLoading's default leaves it). An evicted image
/// is dropped, not disposed: a view may still show it.
/// </summary>
public sealed class SkiaMemoryCache : IMemoryCache<SkiaCachedImage>
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, LinkedListNode<Entry>> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<Entry> _recency = new();
    private readonly long _maxBytes;
    private long _bytes;

    private sealed record Entry(string Key, SkiaCachedImage Image, ImageInformation Information, long Bytes);

    public SkiaMemoryCache(IConfiguration configuration)
    {
        long configured = configuration.MaxMemoryCacheSize;
        _maxBytes = configured > 0 ? configured : Math.Max(32L << 20, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 6);
    }

    /// <summary>The bytes the cached images hold.</summary>
    public long ByteCount
    {
        get { lock (_lock) return _bytes; }
    }

    public int Count
    {
        get { lock (_lock) return _entries.Count; }
    }

    public ImageInformation GetInfo(string key)
    {
        lock (_lock)
            return _entries.TryGetValue(key, out var node) ? node.Value.Information : null!;
    }

    public Tuple<SkiaCachedImage, ImageInformation> Get(string key)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue(key, out var node))
                return null!;
            _recency.Remove(node);
            _recency.AddFirst(node);
            return Tuple.Create(node.Value.Image, node.Value.Information);
        }
    }

    public void Add(string key, ImageInformation imageInformation, SkiaCachedImage bitmap)
    {
        if (string.IsNullOrWhiteSpace(key) || bitmap == null)
            return;
        lock (_lock)
        {
            if (_entries.TryGetValue(key, out var existing))
            {
                _recency.Remove(existing);
                _bytes -= existing.Value.Bytes;
            }
            var entry = new Entry(key, bitmap, imageInformation, bitmap.ByteCount);
            var node = _recency.AddFirst(entry);
            _entries[key] = node;
            _bytes += entry.Bytes;

            while (_bytes > _maxBytes && _recency.Count > 1)
            {
                var last = _recency.Last!;
                _recency.RemoveLast();
                _entries.Remove(last.Value.Key);
                _bytes -= last.Value.Bytes;
            }
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _entries.Clear();
            _recency.Clear();
            _bytes = 0;
        }
    }

    public void Remove(string key)
    {
        lock (_lock)
        {
            if (!_entries.Remove(key, out var node))
                return;
            _recency.Remove(node);
            _bytes -= node.Value.Bytes;
        }
    }

    /// <summary>Removes the key and every key built on it (its downsampled and transformed variants).</summary>
    public void RemoveSimilar(string baseKey)
    {
        lock (_lock)
        {
            var prefix = baseKey + ";";
            foreach (var key in _entries.Keys.Where(k => k == baseKey || k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
            {
                var node = _entries[key];
                _entries.Remove(key);
                _recency.Remove(node);
                _bytes -= node.Value.Bytes;
            }
        }
    }
}
