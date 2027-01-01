using System.ComponentModel;
using BenchmarkDotNet.Attributes;
using HKW.HKWUtils;
using HKW.HKWUtils.Collections;
using HKW.HKWUtils.Extensions;
using HKW.HKWUtils.Observable;

namespace BenchmarkTest;

[MemoryDiagnoser]
public class EventArgsBenchmarks
{
    private static readonly PropertyChangedEventArgs _countChangedArgs = new("Count");
    private PropertyChangedEventArgs? _received;

    [Params(false, true)]
    public bool Subscribed { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _received = null;
        PropertyChanged = Subscribed ? OnChanged : null;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs args) => _received = args;

    // 每次调用只通知一次, 无订阅时条件调用也不会创建参数.
    [Benchmark(Baseline = true)]
    public void Allocate() => PropertyChanged?.Invoke(this, new("Count"));

    [Benchmark]
    public void LocalCache() => PropertyChanged?.Invoke(this, _countChangedArgs);

    [Benchmark]
    public void PublicCache() => PropertyChanged?.Invoke(this, PropertyChangedArgsCache.Count);

    [GlobalCleanup]
    public void Validate()
    {
        if (Subscribed ? _received?.PropertyName != "Count" : _received is not null)
            throw new InvalidOperationException(
                "Event delivery does not match the subscription state."
            );
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;
}

[MemoryDiagnoser]
public class GeometryNotificationBenchmarks
{
    [Params(false, true)]
    public bool Subscribed { get; set; }

    private ObservablePoint<int> _point = null!;
    private long _changing;
    private long _changed;

    [GlobalSetup]
    public void Setup()
    {
        _point = new(0, 1);
        _changing = _changed = 0;
        if (Subscribed)
        {
            _point.PropertyChanging += (_, _) => _changing++;
            _point.PropertyChanged += (_, _) => _changed++;
        }
    }

    [Benchmark]
    public int EqualAssignment()
    {
        _point.X = _point.X;
        return _point.X;
    }

    [Benchmark]
    public int ChangedAssignment()
    {
        _point.X ^= 1;
        return _point.X;
    }

    [GlobalCleanup]
    public void Validate()
    {
        var before = _point.X;
        var changing = _changing;
        var changed = _changed;
        if (EqualAssignment() != before || _changing != changing || _changed != changed)
            throw new InvalidOperationException("Equal geometry assignment must not notify.");
        var expectedEvents = Subscribed ? 2 : 0;
        if (
            ChangedAssignment() != (before ^ 1)
            || _changing - changing != expectedEvents
            || _changed - changed != expectedEvents
        )
            throw new InvalidOperationException(
                "Changed geometry assignment must update and notify derived properties."
            );
    }
}

[MemoryDiagnoser]
public class BindingSetBenchmarks
{
    public enum Backend
    {
        HashSet,
        OrderedHashSet,
        SortedSet,
    }

    [Params(64, 1024)]
    public int Count { get; set; }

    [Params(false, true)]
    public bool CustomEvents { get; set; }

    [ParamsAllValues]
    public Backend Target { get; set; }

    internal ObservableSet<int> Source { get; private set; } = null!;
    internal ISet<int> Projection { get; private set; } = null!;
    private IDisposable _binding = null!;

    internal ISet<int> CreateTarget() =>
        Target switch
        {
            Backend.HashSet => new HashSet<int>(),
            Backend.OrderedHashSet => new OrderedHashSet<int>(),
            Backend.SortedSet => new SortedSet<int>(),
            _ => throw new ArgumentOutOfRangeException(nameof(Target)),
        };

    // 每轮仅调用一次, 计时不含建集和绑定. 一次测量包含 Count 次单项通知.
    [IterationSetup(Target = nameof(Append))]
    public void SetupAppend() => Bind(new ObservableSet<int>(Count));

    [IterationSetup(Target = nameof(Remove))]
    public void SetupRemove() => Bind(new ObservableSet<int>(Enumerable.Range(0, Count)));

    private void Bind(ObservableSet<int> source)
    {
        Source = source;
        Projection = CreateTarget();
        _binding = CustomEvents ? source.BindingSetX(Projection) : source.BindingSet(Projection);
    }

    [Benchmark]
    public int Append()
    {
        for (var i = 0; i < Count; i++)
            Source.Add(i);
        return Projection.Count;
    }

    [Benchmark]
    public int Remove()
    {
        for (var i = 0; i < Count; i++)
            Source.Remove(i);
        return Projection.Count;
    }

    [IterationCleanup]
    public void Cleanup() => _binding.Dispose();
}

[MemoryDiagnoser]
public class BindingBatchBenchmarks
{
    [Params(64, 1024)]
    public int Count { get; set; }

    [Params(false, true)]
    public bool CustomEvents { get; set; }

    private ObservableList<int> _source = null!;
    private List<int> _target = null!;
    private int[] _items = null!;
    private IDisposable _binding = null!;

    [GlobalSetup]
    public void Setup()
    {
        _items = Enumerable.Range(0, Count).ToArray();
        _source = new(Count);
        _target = new(Count);
        _binding = CustomEvents ? _source.BindingListX(_target) : _source.BindingList(_target);
    }

    // 一次清空及 Count 项添加, 当前列表按项发布事件, 不是单个范围通知.
    // 复用容量, 不包含建立绑定成本, 所有逐项通知和目标同步均包含在计时内.
    [Benchmark]
    public int ClearAndAddBatch()
    {
        _source.Clear();
        _source.AddRange(_items);
        return _target.Count;
    }

    public void Validate()
    {
        if (_source.SequenceEqual(_items) is false || _target.SequenceEqual(_items) is false)
            throw new InvalidOperationException(
                "Bound target contents do not match the source batch."
            );
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        try
        {
            Validate();
        }
        finally
        {
            _binding.Dispose();
        }
    }
}
