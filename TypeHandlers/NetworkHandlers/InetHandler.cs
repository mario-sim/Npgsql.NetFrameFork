using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Npgsql.BackendMessages;
using Npgsql.PostgresTypes;
using Npgsql.TypeHandling;
using Npgsql.TypeMapping;
using NpgsqlTypes;
#pragma warning disable 618
namespace Npgsql.TypeHandlers.NetworkHandlers {
	/// <summary>
	/// A type handler for the PostgreSQL cidr data type.
	/// </summary>
	/// <remarks>
	/// See http://www.postgresql.org/docs/current/static/datatype-net-types.html.
	///
	/// The type handler API allows customizing Npgsql's behavior in powerful ways. However, although it is public, it
	/// should be considered somewhat unstable, and  may change in breaking ways, including in non-major releases.
	/// Use it at your own risk.
	/// </remarks>
	[TypeMapping(
		"inet",
		NpgsqlDbType.Inet,
		new[] { typeof(IPAddress), typeof((IPAddress Address, int Subnet)), typeof(NpgsqlInet) })]
	public class InetHandler : NpgsqlSimpleTypeHandlerWithPsv<IPAddress, (IPAddress Address, int Subnet)>,
		INpgsqlSimpleTypeHandler<NpgsqlInet> {
		// ReSharper disable InconsistentNaming
		const byte IPv4 = 2;
		const byte IPv6 = 3;
		// ReSharper restore InconsistentNaming
		/// <inheritdoc />
		public InetHandler(PostgresType postgresType) : base(postgresType) { }
		#region Read
		/// <inheritdoc />
		public override IPAddress Read(NpgsqlReadBuffer buf, int len, FieldDescription fieldDescription = null)
			=> DoRead(buf, len, fieldDescription, false).Address;
#pragma warning disable CA1801 // Review unused parameters
		internal static (IPAddress Address, int Subnet) DoRead(
			NpgsqlReadBuffer buf,
			int len,
			FieldDescription fieldDescription,
			bool isCidrHandler) {
			buf.ReadByte(); // addressFamily
			var mask = buf.ReadByte();
			var isCidr = buf.ReadByte() == 1;
			Debug.Assert(isCidrHandler == isCidr);
			var numBytes = buf.ReadByte();
			var bytes = new byte[numBytes];
			for (var i = 0; i < numBytes; i++)
				bytes[i] = buf.ReadByte();
			return (new IPAddress(bytes), mask);
		}
#pragma warning restore CA1801 // Review unused parameters
		/// <inheritdoc />
		protected override (IPAddress Address, int Subnet) ReadPsv(NpgsqlReadBuffer buf, int len, FieldDescription fieldDescription = null)
			=> DoRead(buf, len, fieldDescription, false);
		NpgsqlInet INpgsqlSimpleTypeHandler<NpgsqlInet>.Read(NpgsqlReadBuffer buf, int len, FieldDescription fieldDescription) {
			var (address, subnet) = DoRead(buf, len, fieldDescription, false);
			return new NpgsqlInet(address, subnet);
		}
		#endregion Read
		#region Write

		/// <inheritdoc />
		protected internal override int ValidateObjectAndGetLength(object value, ref NpgsqlLengthCache lengthCache, NpgsqlParameter parameter) {
			if (value == null)
				return -1;
			if (value is DBNull)
				return -1;
			if (value is IPAddress ip)
				return ValidateAndGetLength(ip, parameter);
			if (value is ValueTuple<IPAddress, int> tup)
				return ValidateAndGetLength(tup, parameter);
			if (value is NpgsqlInet inet)
				return ValidateAndGetLength(inet, parameter);
			throw new InvalidCastException(
				$"Can't write CLR type {value.GetType().Name} to database type {PgDisplayName}");
		}
		/// <inheritdoc />
		protected internal override Task WriteObjectWithLength(object value, NpgsqlWriteBuffer buf,
			NpgsqlLengthCache lengthCache, NpgsqlParameter parameter, bool async) {
			if (value is DBNull)
				return WriteWithLengthInternal(DBNull.Value, buf, lengthCache, parameter, async);
			if (value is IPAddress ip)
				WriteWithLengthInternal(ip, buf, lengthCache, parameter, async);
			if (value is ValueTuple<IPAddress, int> tup)
				return WriteWithLengthInternal(tup, buf, lengthCache, parameter, async);
			if (value is NpgsqlInet inet)
				return WriteWithLengthInternal(inet, buf, lengthCache, parameter, async);
			throw new InvalidCastException(
				$"Can't write CLR type {value.GetType().Name} to database type {PgDisplayName}");
		}
		/// <inheritdoc />
		public override int ValidateAndGetLength(IPAddress value, NpgsqlParameter parameter)
			=> GetLength(value);
		/// <inheritdoc />
		public override int ValidateAndGetLength((IPAddress Address, int Subnet) value, NpgsqlParameter parameter)
			=> GetLength(value.Address);
		/// <inheritdoc />
		public int ValidateAndGetLength(NpgsqlInet value, NpgsqlParameter parameter)
			=> GetLength(value.Address);
		/// <inheritdoc />
		public override void Write(IPAddress value, NpgsqlWriteBuffer buf, NpgsqlParameter parameter)
			=> DoWrite(value, -1, buf, false);
		/// <inheritdoc />
		public override void Write((IPAddress Address, int Subnet) value, NpgsqlWriteBuffer buf, NpgsqlParameter parameter)
			=> DoWrite(value.Address, value.Subnet, buf, false);
		/// <inheritdoc />
		public void Write(NpgsqlInet value, NpgsqlWriteBuffer buf, NpgsqlParameter parameter)
			=> DoWrite(value.Address, value.Netmask, buf, false);
		internal static void DoWrite(IPAddress ip, int mask, NpgsqlWriteBuffer buf, bool isCidrHandler) {
			switch (ip.AddressFamily) {
				case AddressFamily.InterNetwork:
					buf.WriteByte(IPv4);
					if (mask == -1)
						mask = 32;
					break;
				case AddressFamily.InterNetworkV6:
					buf.WriteByte(IPv6);
					if (mask == -1)
						mask = 128;
					break;
				default:
					throw new InvalidCastException($"Can't handle IPAddress with AddressFamily {ip.AddressFamily}, only InterNetwork or InterNetworkV6!");
			}
			buf.WriteByte((byte)mask);
			buf.WriteByte((byte)(isCidrHandler ? 1 : 0));  // Ignored on server side
			var bytes = ip.GetAddressBytes();
			buf.WriteByte((byte)bytes.Length);
			buf.WriteBytes(bytes, 0, bytes.Length);
		}
		internal static int GetLength(IPAddress value) {
			if (value.AddressFamily == AddressFamily.InterNetwork)
				return 8;
			if (value.AddressFamily == AddressFamily.InterNetworkV6)
				return 20;
			throw new InvalidCastException(
				$"Can't handle IPAddress with AddressFamily {value.AddressFamily}, only InterNetwork or InterNetworkV6!");
		}
		#endregion Write
	}
}
