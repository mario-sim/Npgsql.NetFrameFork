
namespace Npgsql.PostgresTypes {
	/// <summary>
	/// Represents a PostgreSQL base data type, which is a simple scalar value.
	/// </summary>
	public class PostgresBaseType : PostgresType {
		/// <inheritdoc/>
		protected internal PostgresBaseType(string ns, string internalName, uint oid)
			: base(ns, TranslateInternalName(internalName), internalName, oid) { }
		/// <inheritdoc/>
		internal override string GetPartialNameWithFacets(int typeModifier) {
			var facets = GetFacets(typeModifier);
			if (facets == PostgresFacets.None)
				return Name;
			// Special case for timestamptz and timetz where the facet is embedded in the middle
			if (Name == "timestamp with time zone")
				return $"timestamp{facets} with time zone";
			if (Name == "time with time zone")
				return $"time{facets} with time zone";
			return $"{Name}{facets}";
		}
		internal override PostgresFacets GetFacets(int typeModifier) {
			if (typeModifier == -1)
				return PostgresFacets.None;
			switch (Name) {
				case "character":
					return new PostgresFacets(typeModifier - 4, null, null);
				case "character varying":
					return new PostgresFacets(typeModifier - 4, null, null);  // Max length
				case "numeric":
				case "decimal":
					// See http://stackoverflow.com/questions/3350148/where-are-numeric-precision-and-scale-for-a-field-found-in-the-pg-catalog-tables
					var precision = ((typeModifier - 4) >> 16) & 65535;
					var scale = (typeModifier - 4) & 65535;
					return new PostgresFacets(null, precision, scale == 0 ? (int?)null : scale);
				case "timestamp":
				case "time":
				case "interval":
				case "timestamp with time zone":
				case "time with time zone":
					precision = typeModifier & 0xFFFF;
					return new PostgresFacets(null, precision, null);
				case "bit":
				case "bit varying":
					return new PostgresFacets(typeModifier, null, null);
				default:
					return PostgresFacets.None;
			}
		}
		// The type names returned by PostgreSQL are internal names (int4 instead of
		// integer). We perform translation to the user-facing standard names.
		// https://www.postgresql.org/docs/current/static/datatype.html#DATATYPE-TABLE
		static string TranslateInternalName(string internalName) {
			if (internalName == "bool")
				return "boolean";
			if (internalName == "bpchar")
				return "character";
			if (internalName == "decimal")
				return "numeric";
			if (internalName == "float4")
				return "real";
			if (internalName == "float8")
				return "double precision";
			if (internalName == "int2")
				return "smallint";
			if (internalName == "int4")
				return "integer";
			if (internalName == "int8")
				return "bigint";
			if (internalName == "timetz")
				return "time with time zone";
			if (internalName == "timestamptz")
				return "timestamp with time zone";
			if (internalName == "varbit")
				return "bit varying";
			if (internalName == "varchar")
				return "character varying";
			return internalName;
		}
	}
}
