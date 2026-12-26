using System.Linq.Expressions;
using System.Reflection;

namespace Sovereign.Core;

// Save models form a tree. References between entities use IDs. Generate the copy operations
// once so newly added model properties participate without a second handwritten save schema.
internal static class CampaignSnapshot
{
    private static readonly Lazy<Func<GameState, GameState>> Copier = new(() =>
        (Func<GameState, GameState>)Build(typeof(GameState), new HashSet<Type>()).Compile());

    internal static GameState Capture(GameState source) => Copier.Value(source);
    internal static void Prepare() => _ = Copier.Value;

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
         type == typeof(LivingStatistics)) &&
        type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .All(field => (type.IsValueType || field.IsInitOnly) && Immutable(field.FieldType));

    private static Expression Copy(Expression source, HashSet<Type> parents)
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
                    definition == typeof(SortedDictionary<,>) && Immutable(args[0]) ? nameof(CopySorted) :
                    definition == typeof(Dictionary<,>) && Immutable(args[0]) ? nameof(CopyMap) :
                    throw new NotSupportedException($"Unsupported save collection {type}");
                copy = Expression.Call(typeof(CampaignSnapshot), method, args, source, Build(args[^1], parents));
            }
        }
        else
        {
            if (!type.IsSealed || type.IsValueType || type.Assembly != typeof(GameState).Assembly)
                throw new NotSupportedException($"Unsupported save type {type}");
            var result = Expression.Variable(type, "copy");
            var clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var steps = new List<Expression> { Expression.Assign(result, Expression.Convert(Expression.Call(source, clone), type)) };
            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (Immutable(property.PropertyType)) continue;
                if (!property.CanWrite) throw new NotSupportedException($"Read-only reference {type}.{property.Name}");
                steps.Add(Expression.Assign(Expression.Property(result, property), Copy(Expression.Property(source, property), parents)));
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

    private static SortedSet<T> CopySet<T>(SortedSet<T> source) => new(source, source.Comparer);

    private static SortedDictionary<K, V> CopyIndex<K, V>(SortedDictionary<K, V> source) where K : notnull =>
        new(source, source.Comparer);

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
