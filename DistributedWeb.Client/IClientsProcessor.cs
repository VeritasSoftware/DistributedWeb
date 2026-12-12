using System;
using System.Threading.Tasks;

namespace DistributedWeb.Client
{
    public interface IClientsProcessor
    {
        event Func<string, string, Task>? OnClientProcessingCompleted;

        Task ProcessClient(Client client);
    }
}