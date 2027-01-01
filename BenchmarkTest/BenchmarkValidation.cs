using System.Collections.Specialized;
using HKW.HKWUtils.Extensions;
using HKW.HKWUtils.Observable;

namespace BenchmarkTest;

internal static class BenchmarkValidation
{
    public static void Run()
    {
        // 首次枚举验证必须先于稳态验证, 真正冷测量仍由独立进程完成.
        var cold = new EnumFirstUseBenchmarks();
        cold.FirstGetInfo();
        cold.Validate();
        var steady = new EnumSteadyBenchmarks();
        steady.Setup();
        EnumSteadyBenchmarks.Validate(steady.GetInfo());
        Console.WriteLine("PASS enum first-use and steady-state metadata");

        foreach (var length in new[] { 2048, 2049 })
        {
            var span = new SpanPoolBenchmarks { Length = length };
            span.Setup();
            span.Validate(span.ToPascal());
            Console.WriteLine($"PASS span length={length}, output length={span.ToPascal().Length}");
        }

        foreach (var subscribed in new[] { false, true })
        {
            var events = new EventArgsBenchmarks { Subscribed = subscribed };
            foreach (
                var invoke in new Action[]
                {
                    events.Allocate,
                    events.LocalCache,
                    events.PublicCache,
                }
            )
            {
                events.Setup();
                invoke();
                events.Validate();
            }
            var geometry = new GeometryNotificationBenchmarks { Subscribed = subscribed };
            geometry.Setup();
            geometry.Validate();
            geometry.Validate();
            Console.WriteLine(
                $"PASS event delivery and geometry notifications, subscribed={subscribed}"
            );
        }

        foreach (var count in new[] { 64, 1024 })
        {
            var collection = new CollectionFastPathBenchmarks { Count = count };
            collection.Setup();
            for (var repeat = 0; repeat < 2; repeat++)
            {
                if (collection.InsertRangeNonAliased() != count)
                    throw new InvalidOperationException("Insertion returned an incorrect count.");
                collection.Validate();
            }

            var filter = new FilterUpdateBenchmarks { Count = count };
            filter.Setup();
            filter.RefreshUnchanged();
            filter.Validate();
            filter.ReplaceMiddle();
            filter.Validate();
            filter.ReplaceMiddle();
            filter.Validate();

            var bidirectional = new BidirectionalBenchmarks { Count = count };
            bidirectional.Setup();
            try
            {
                bidirectional.Validate();
            }
            finally
            {
                bidirectional.Cleanup();
            }

            foreach (var customEvents in new[] { false, true })
            {
                foreach (var target in Enum.GetValues<BindingSetBenchmarks.Backend>())
                {
                    var set = new BindingSetBenchmarks
                    {
                        Count = count,
                        CustomEvents = customEvents,
                        Target = target,
                    };
                    for (var repeat = 0; repeat < 2; repeat++)
                    {
                        ValidateSet(set, append: true);
                        ValidateSet(set, append: false);
                    }
                    if (customEvents is false)
                        ValidateDuplicates(set);
                    Console.WriteLine(
                        $"PASS set append/remove, count={count}, target={target}, customEvents={customEvents}"
                    );
                }
                var binding = new BindingBatchBenchmarks
                {
                    Count = count,
                    CustomEvents = customEvents,
                };
                binding.Setup();
                try
                {
                    for (var repeat = 0; repeat < 2; repeat++)
                    {
                        if (binding.ClearAndAddBatch() != count)
                            throw new InvalidOperationException(
                                "Binding returned an incorrect count."
                            );
                        binding.Validate();
                    }
                }
                finally
                {
                    binding.Cleanup();
                }
            }
            Console.WriteLine(
                $"PASS collection, filtering, bidirectional snapshots/frozen build and binding batches, count={count}"
            );
        }
        Console.WriteLine("PASS all benchmark correctness checks");
    }

    private static void ValidateSet(BindingSetBenchmarks set, bool append)
    {
        if (append)
            set.SetupAppend();
        else
            set.SetupRemove();
        try
        {
            var events = 0;
            void CheckEvent(int value)
            {
                if (value != events || set.Projection.Contains(value) != append)
                    throw new InvalidOperationException(
                        "Incorrect set notification or projected value."
                    );
                events++;
            }

            ValidateContents(set, append ? 0 : set.Count);
            if (set.CustomEvents)
                set.Source.SetChanged += (_, e) =>
                {
                    if (e.Action != (append ? SetChangeAction.Add : SetChangeAction.Remove))
                        throw new InvalidOperationException("Unexpected set action.");
                    CheckEvent((append ? e.NewItems : e.OldItems)!.Single());
                };
            else
                set.Source.CollectionChanged += (_, e) =>
                {
                    if (
                        e.Action
                        != (
                            append
                                ? NotifyCollectionChangedAction.Add
                                : NotifyCollectionChangedAction.Remove
                        )
                    )
                        throw new InvalidOperationException("Unexpected collection action.");
                    CheckEvent((append ? e.NewItems : e.OldItems)!.Cast<int>().Single());
                };
            var result = append ? set.Append() : set.Remove();
            if (events != set.Count || result != (append ? set.Count : 0))
                throw new InvalidOperationException("Incorrect notification or projection count.");
            ValidateContents(set, result);
        }
        finally
        {
            set.Cleanup();
        }
    }

    private static void ValidateContents(BindingSetBenchmarks set, int count)
    {
        var expected = Enumerable.Range(0, count);
        if (set.Source.SetEquals(expected) is false || set.Projection.SetEquals(expected) is false)
            throw new InvalidOperationException("Incorrect set contents.");
    }

    private static void ValidateDuplicates(BindingSetBenchmarks set)
    {
        // 集合源不能包含重复值, 单独使用列表验证标准通道.
        var source = new ObservableList<int>(Enumerable.Range(0, set.Count));
        var target = set.CreateTarget();
        using var binding = source.BindingSet(target);
        source.Add(0);
        if (target.SetEquals(Enumerable.Range(0, set.Count)) is false)
            throw new InvalidOperationException("Duplicate addition changed the projection.");
        source.RemoveAt(0);
        if (target.SetEquals(Enumerable.Range(0, set.Count)) is false)
            throw new InvalidOperationException("Removing one duplicate lost the projected value.");
        source.RemoveAt(source.Count - 1);
        if (target.SetEquals(Enumerable.Range(1, set.Count - 1)) is false)
            throw new InvalidOperationException("Removing the last duplicate left a stale value.");
    }
}
