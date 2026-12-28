using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public interface IProcessingInstanceDispatcher
    {
        Task DispatchAsync(string responseId);
    }

    public interface IProcessingInstanceDispatcher<TData>
    {
        Task DispatchAsync(string responseId, TData data);
    }
}
