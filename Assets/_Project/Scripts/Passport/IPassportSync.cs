using System.Threading;
using System.Threading.Tasks;

namespace DharohAR.Passport
{
    /// <summary>Sends pending passport changes to the server and merges the result (Track B).</summary>
    public interface IPassportSync
    {
        /// <summary>Returns true when the pending changes were accepted and can be cleared.</summary>
        Task<bool> SyncAsync(PassportData data, CancellationToken ct = default);
    }

    /// <summary>Track A: nothing to sync to; changes stay pending.</summary>
    public class NoopPassportSync : IPassportSync
    {
        public Task<bool> SyncAsync(PassportData data, CancellationToken ct = default) => Task.FromResult(false);
    }
}
