using Npgsql.BackendMessages;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Npgsql.TypeHandling;
namespace Npgsql
{
    static class ThrowHelper
    {
        
        internal static void ThrowInvalidCastException_NotSupportedType(NpgsqlTypeHandler handler, NpgsqlParameter parameter, Type type)
        {
            var parameterName = parameter == null
                ? null
                : parameter.TrimmedName == string.Empty
                    ? $"${parameter.Collection.IndexOf(parameter) + 1}"
                    : parameter.TrimmedName;
            throw new InvalidCastException(parameterName == null
                ? $"Cannot write a value of CLR type '{type}' as database type '{handler.PgDisplayName}'."
                : $"Cannot write a value of CLR type '{type}' as database type '{handler.PgDisplayName}' for parameter '{parameterName}'.");
        }
        
        internal static void ThrowInvalidCastException_NoValue(FieldDescription field) =>
            throw new InvalidCastException($"Column '{field.Name}' == null.");
        
        internal static void ThrowInvalidOperationException_NoPropertyGetter(Type type, MemberInfo property) =>
            throw new InvalidOperationException($"Composite type '{type}' cannot be written because the '{property}' property has no getter.");
        
        internal static void ThrowInvalidOperationException_NoPropertySetter(Type type, MemberInfo property) =>
            throw new InvalidOperationException($"Composite type '{type}' cannot be read because the '{property}' property has no setter.");
        
        internal static void ThrowInvalidOperationException_BinaryImportParametersMismatch(int columnCount, int valueCount) =>
            throw new InvalidOperationException($"The binary import operation was started with {columnCount} column(s), but {valueCount} value(s) were provided.");
    }
}
