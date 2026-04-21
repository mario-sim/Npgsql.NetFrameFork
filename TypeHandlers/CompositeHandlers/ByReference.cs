
// Only used for value types, but can't constrain because MappedCompositeHandler isn't constrained
namespace Npgsql.TypeHandlers.CompositeHandlers
{
    sealed class ByReference<T>
    {
        public T Value;
    }
}
