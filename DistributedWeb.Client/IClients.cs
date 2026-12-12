using System;
using System.Threading.Tasks;

namespace DistributedWeb.Client
{
    public interface IClients
    {
        int Count { get; }
        event Func<Client, Task>? OnClientAdded;
        Client? Remove(string requestId);
        void Add(Client client);
        Client? Get(string requestId);
    }
}