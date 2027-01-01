using System.Linq.Expressions;
using System.Reflection;

namespace Sovereign.Core;

// Save models form a tree. References between entities use IDs. Generate the copy operations
// once so newly added model properties participate without a second handwritten save schema.
internal static class CampaignSnapshot
{
    private sealed class CaptureWork
    {
        public readonly List<Action> Rebuild = [];
        public Task? Nations;
    }

    private static readonly Lazy<Func<GameState, CaptureWork?, GameState>> Copier = new(() =>
    {
        var source = Expression.Parameter(typeof(GameState), "source");
        var pending = Expression.Parameter(typeof(CaptureWork), "pending");
        return Expression.Lambda<Func<GameState, CaptureWork?, GameState>>(
            Copy(source, [], pending), source, pending).Compile();
    });

    internal static GameState Capture(GameState source) => Copier.Value(source, null);
    internal static void Prepare() => _ = Copier.Value;

    // Copy every mutable value at the captured tick. The writer can assemble
    // large indexes from these private rows without reading the simulation.
    // Publishing through Lazy also handles a retry after a failed write.
    internal static Lazy<GameState> CaptureForWrite(GameState source)
    {
        var pending = new CaptureWork();
        GameState detached;
        try { detached = Copier.Value(source, pending); }
        finally
        {
            // No copy job may read the campaign once input or simulation
            // resumes. This includes a failure elsewhere in the snapshot.
            pending.Nations?.GetAwaiter().GetResult();
        }
        var rebuild = pending.Rebuild;
        return new Lazy<GameState>(() =>
        {
            foreach (var assemble in rebuild) assemble();
            return detached;
        });
    }

    private static LambdaExpression Build(Type type, HashSet<Type> parents)
    {
        var source = Expression.Parameter(type, "source");
        var body = Copy(source, parents);
        return Expression.Lambda(body, source);
    }

    // Completed historical records can be shared, but never their mutable
    // containers. Recheck every field so adding a mutable property in future
    // cannot silently share it with the writer.
    private static bool Immutable(Type type) => type == typeof(string) || type.IsPrimitive || type.IsEnum ||
        type == typeof(System.Collections.Immutable.ImmutableArray<int>) ||
        type == typeof(System.Collections.Immutable.ImmutableArray<Culture>) ||
        (type.IsValueType || type == typeof(HistoricalEvent) || type == typeof(ArchivedCitizen) ||
         type == typeof(NationAtDate) || type == typeof(TownAtDate) || type == typeof(NationStatistics) ||
         type == typeof(LivingStatistics) || type == typeof(WildTraits) || type == typeof(FoodSample) ||
         type == typeof(FoodSettings) || type == typeof(AcademicRecord)) &&
        type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .All(field => (type.IsValueType || field.IsInitOnly) && Immutable(field.FieldType));

    private static Expression Copy(Expression source, HashSet<Type> parents, Expression? pending = null)
    {
        Type type = source.Type;
        if (Immutable(type)) return source;
        if (!parents.Add(type)) throw new NotSupportedException($"Recursive save type {type}");
        Expression copy;
        if (type.IsArray && type.GetArrayRank() == 1)
        {
            Type element = type.GetElementType()!;
            copy = Immutable(element) ? Expression.Convert(Expression.Call(source, nameof(Array.Clone), null), type) :
                Expression.Call(typeof(CampaignSnapshot), nameof(CopyArray), [element], source, Build(element, parents));
        }
        else if (type.IsGenericType)
        {
            Type definition = type.GetGenericTypeDefinition();
            Type[] args = type.GetGenericArguments();
            if (definition == typeof(List<>) && Immutable(args[0]))
                copy = Expression.New(type.GetConstructor([typeof(IEnumerable<>).MakeGenericType(args[0])])!, source);
            else if (definition == typeof(SortedSet<>) && Immutable(args[0]))
                copy = Expression.Call(typeof(CampaignSnapshot), nameof(CopySet), args, source);
            else if (definition == typeof(SortedDictionary<,>) && Immutable(args[0]) && Immutable(args[1]))
                copy = Expression.Call(typeof(CampaignSnapshot), nameof(CopyIndex), args, source);
            else
            {
                string method = definition == typeof(List<>) ? nameof(CopyList) :
                    definition == typeof(SortedList<,>) && Immutable(args[0]) ? nameof(CopyDense) :
                    definition == typeof(SortedDictionary<,>) && Immutable(args[0]) ? nameof(CopySorted) :
                    definition == typeof(Dictionary<,>) && Immutable(args[0]) ? nameof(CopyMap) :
                    throw new NotSupportedException($"Unsupported save collection {type}");
                var item = Build(args[^1], parents);
                string? detach = method switch
                {
                    nameof(CopyList) when args[0] == typeof(Nation) => nameof(DetachNations),
                    nameof(CopySorted) => nameof(DetachSorted),
                    nameof(CopyDense) => nameof(DetachDense),
                    _ => null
                };
                copy = detach != null && pending is not null
                    ? Expression.Call(typeof(CampaignSnapshot), detach, args, source, item, pending)
                    : Expression.Call(typeof(CampaignSnapshot), method, args, source, item);
            }
        }
        else
        {
            if (!type.IsSealed || type.IsValueType || type.Assembly != typeof(GameState).Assembly)
                throw new NotSupportedException($"Unsupported save type {type}");
            var result = Expression.Variable(type, "copy");
            var clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var steps = new List<Expression> { Expression.Assign(result, Expression.Convert(Expression.Call(source, clone), type)) };
            // Movement hints can refer to a mutable array of traffic slots.
            // They belong to the live grid only and are not serialised.
            if (type == typeof(Citizen))
                steps.Add(Expression.Assign(Expression.Field(result, nameof(Citizen.StepHints)), Expression.Default(typeof(StepHints))));
            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (Immutable(property.PropertyType)) continue;
                if (!property.CanWrite) throw new NotSupportedException($"Read-only reference {type}.{property.Name}");
                steps.Add(Expression.Assign(Expression.Property(result, property), Copy(Expression.Property(source, property), parents, type == typeof(GameState) ? pending : null)));
            }
            steps.Add(result);
            copy = Expression.Block([result], steps);
        }
        parents.Remove(type);
        return Expression.Condition(Expression.ReferenceEqual(source, Expression.Constant(null, type)), Expression.Default(type), copy);
    }

    private static T[] CopyArray<T>(T[] source, Func<T, T> copy)
    {
        var target = new T[source.Length];
        for (int i = 0; i < source.Length; i++) target[i] = copy(source[i]);
        return target;
    }

    private static List<T> CopyList<T>(List<T> source, Func<T, T> copy)
    {
        var target = new List<T>(source.Count);
        foreach (var value in source) target.Add(copy(value));
        return target;
    }

    // On a large map the government and research records can take as
    // long to detach as the citizens. They have a separate destination
    // and no dependence on the dense indexes or the writer's rebuild list.
    private static List<T> DetachNations<T>(List<T> source, Func<T, T> copy, CaptureWork? pending)
    {
        if (pending == null || source.Count < 8 || Environment.ProcessorCount < 6)
            return CopyList(source, copy);
        var target = new List<T>(source.Count);
        pending.Nations = Task.Run(() =>
        {
            foreach (var nation in source) target.Add(copy(nation));
        });
        return target;
    }

    private static SortedSet<T> CopySet<T>(SortedSet<T> source) => new(source, source.Comparer);

    private static SortedDictionary<K, V> CopyIndex<K, V>(SortedDictionary<K, V> source) where K : notnull =>
        new(source, source.Comparer);

    private static SortedDictionary<K, V> DetachSorted<K, V>(SortedDictionary<K, V> source, Func<V, V> copy,
        CaptureWork? pending) where K : notnull
    {
        if (pending is null || source.Count < 512) return CopySorted(source, copy);
        var target = new SortedDictionary<K, V>(source.Comparer);
        // Each pending save owns its rental until the writer finishes.
        // An obsolete, never-read capture simply becomes collectible.
        var pool = System.Buffers.ArrayPool<KeyValuePair<K, V>>.Shared;
        var rows = pool.Rent(source.Count);
        int count = 0;
        foreach (var pair in source) rows[count++] = new(pair.Key, copy(pair.Value));
        pending.Rebuild.Add(() =>
        {
            try
            {
                for (int i = 0; i < count; i++)
                    target.Add(rows[i].Key, rows[i].Value);
            }
            finally
            {
                pool.Return(rows, clearArray: true);
            }
        });
        return target;
    }

    // Citizens and buildings are dense lists. Detach their values while
    // the owner holds the committed tick. The writer can then build the
    // sorted indexes without retaining anything from the live collections.
    private static SortedList<K,V> DetachDense<K,V>(SortedList<K,V> source, Func<V,V> copy,
        CaptureWork? pending) where K : notnull
    {
        int count = source.Count;
        if (pending == null || count < 512) return CopyDense(source, copy);
        var target = new SortedList<K,V>(count, source.Comparer);
        var rows = System.Buffers.ArrayPool<KeyValuePair<K,V>>.Shared.Rent(count);
        try
        {
            CopyRows(source, copy, rows, count);
        }
        catch
        {
            System.Buffers.ArrayPool<KeyValuePair<K,V>>.Shared.Return(rows, clearArray: true);
            throw;
        }
        pending.Rebuild.Add(() =>
        {
            try
            {
                for (int i = 0; i < count; i++) target.Add(rows[i].Key, rows[i].Value);
            }
            finally
            {
                System.Buffers.ArrayPool<KeyValuePair<K,V>>.Shared.Return(rows, clearArray: true);
            }
        });
        return target;
    }

    private static void CopyRows<K,V>(SortedList<K,V> source, Func<V,V> copy,
        KeyValuePair<K,V>[] rows, int count) where K : notnull
    {
        // A range owns distinct rows. Join before the next command, even
        // if the player switches slots or pauses during the following draw.
        // A three-core game can still detach two disjoint ranges while
        // leaving the third core available to the renderer and writer.
        int ranges = Math.Min(Math.Min(4, Math.Max(1, Environment.ProcessorCount - 1)), count / 768);
        void Range(int first, int end)
        {
            for (int i = first; i < end; i++)
                rows[i] = new(source.GetKeyAtIndex(i), copy(source.GetValueAtIndex(i)));
        }
        if (ranges < 2) Range(0, count);
        else Parallel.For(0, ranges, i => Range(i * count / ranges, (i + 1) * count / ranges));
    }

    private static SortedList<K,V> CopyDense<K,V>(SortedList<K,V> source,Func<V,V> copy) where K:notnull
    {
        var target=new SortedList<K,V>(source.Count,source.Comparer);
        for(int i=0;i<source.Count;i++)target.Add(source.GetKeyAtIndex(i),copy(source.GetValueAtIndex(i)));
        return target;
    }

    private static SortedDictionary<K, V> CopySorted<K, V>(SortedDictionary<K, V> source, Func<V, V> copy) where K : notnull
    {
        var target = new SortedDictionary<K, V>(source.Comparer);
        foreach (var pair in source) target.Add(pair.Key, copy(pair.Value));
        return target;
    }

    private static Dictionary<K, V> CopyMap<K, V>(Dictionary<K, V> source, Func<V, V> copy) where K : notnull
    {
        var target = new Dictionary<K, V>(source.Count, source.Comparer);
        foreach (var pair in source) target.Add(pair.Key, copy(pair.Value));
        return target;
    }
}
