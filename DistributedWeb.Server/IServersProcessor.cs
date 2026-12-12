using System.Threading.Tasks;

namespace DistributedWeb.Server
{
    public interface IServersProcessor
    {
        Task ProcessServerAsync(Server server);
    }
}