using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public interface IServers
    {
        Task AddAsync(string responseId, IProcessingInstanceDispatcher addProcessingInstance);
    }
}