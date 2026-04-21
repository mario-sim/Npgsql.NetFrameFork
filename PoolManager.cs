using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
namespace Npgsql {
	/// <summary>
	/// Provides lookup for a pool based on a connection string.
	/// </summary>
	/// <remarks>
	/// <see cref="TryGetValue"/> is lock-free, to avoid contention, but the same isn't
	/// true of <see cref="GetOrAdd"/>, which acquires a lock. The calling code always tries
	/// <see cref="TryGetValue"/> before trying to <see cref="GetOrAdd"/>.
	/// </remarks>
	static class PoolManager {
		internal const int InitialPoolsSize = 10;
		static readonly object Lock = new object();
		static volatile (string Key, ConnectorPool Pool)[] _pools = new (string, ConnectorPool)[InitialPoolsSize];
		static volatile int _nextSlot;
		internal static (string Key, ConnectorPool Pool)[] Pools => _pools;
		internal static bool TryGetValue(string key, out ConnectorPool pool) {
			// Note that pools never get removed. _pools is strictly append-only.
			var nextSlot = _nextSlot;
			var pools = _pools;
			var sw = new SpinWait();
			// First scan the pools and do reference equality on the connection strings
			for (var i = 0; i < nextSlot; i++) {
				(string s, ConnectorPool connectorPool) = pools[i];
				if (ReferenceEquals(s, key)) {
					// It's possible that this pool entry is currently being written: the connection string
					// component has already been writte, but the pool component is just about to be. So we
					// loop on the pool until it's non-null
					while (Volatile.Read(ref connectorPool) == null)
						sw.SpinOnce();
					pool = connectorPool;
					return true;
				}
			}
			// Next try value comparison on the strings
			for (var i = 0; i < nextSlot; i++)
			{
				(string s, ConnectorPool connectorPool) = pools[i];
				if (s == key) {
					// See comment above
					while (Volatile.Read(ref connectorPool) == null)
						sw.SpinOnce();
					pool = connectorPool;
					return true;
				}
			}
			pool = null;
			return false;
		}
		internal static ConnectorPool GetOrAdd(string key, ConnectorPool pool) {
			lock (Lock) {
				if (TryGetValue(key, out var result))
					return result;
				// May need to grow the array.
				if (_nextSlot == _pools.Length) {
					var newPools = new (string, ConnectorPool)[_pools.Length * 2];
					Array.Copy(_pools, newPools, _pools.Length);
					_pools = newPools;
				}
				_pools[_nextSlot].Key = key;
				_pools[_nextSlot].Pool = pool;
				Interlocked.Increment(ref _nextSlot);
				return pool;
			}
		}
		internal static void Clear(string connString) {
			if (TryGetValue(connString, out var pool))
				pool.Clear();
		}
		internal static void ClearAll() {
			lock (Lock) {
				var pools = _pools;
				for (var i = 0; i < _nextSlot; i++) {
					(string key, ConnectorPool pool) = pools[i];
					if (key == null)
						return;
					pool?.Clear();
				}
			}
		}
		static PoolManager() {
			// When the appdomain gets unloaded (e.g. web app redeployment) attempt to nicely
			// close idle connectors to prevent errors in PostgreSQL logs (#491).
			AppDomain.CurrentDomain.DomainUnload += (sender, args) => ClearAll();
			AppDomain.CurrentDomain.ProcessExit += (sender, args) => ClearAll();
		}
		/// <summary>
		/// Resets the pool manager to its initial state, for test purposes only.
		/// Assumes that no other threads are accessing the pool.
		/// </summary>
		internal static void Reset() {
			lock (Lock) {
				ClearAll();
				_pools = new (string, ConnectorPool)[InitialPoolsSize];
				_nextSlot = 0;
			}
		}
	}
}
