namespace PianoTiles.Core.Patterns;

/// <summary>Object Pool tổng quát: tái sử dụng đối tượng, tránh new/GC spike trong Update().</summary>
public sealed class ObjectPool<T> where T : class
{
    private readonly Stack<T> _free = new();
    private readonly Func<T> _create;

    public ObjectPool(Func<T> create, int prewarm = 0)
    {
        _create = create ?? throw new ArgumentNullException(nameof(create));
        for (int i = 0; i < prewarm; i++)
        {
            _free.Push(CreateNew());
        }
    }

    /// <summary>Tổng số đối tượng đã thực sự được tạo (new).</summary>
    public int TotalCreated { get; private set; }

    public int InactiveCount => _free.Count;

    public T Get() => _free.Count > 0 ? _free.Pop() : CreateNew();

    public void Release(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _free.Push(item);
    }

    private T CreateNew()
    {
        TotalCreated++;
        return _create();
    }
}
