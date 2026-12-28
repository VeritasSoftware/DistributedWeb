using System;
using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public interface IServers
    {
        Task AddAsync(string responseId, IProcessingInstanceDispatcher addProcessingInstance);
        Task AddAsync(string responseId, Func<Task> dispatchAsync);
    }
}