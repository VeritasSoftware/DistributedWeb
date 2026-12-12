using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public interface IProcessingInstanceDispatcher
    {
        Task DispatchAsync(string responseId);
    }
}
