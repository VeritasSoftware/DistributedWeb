import { ApiResponse } from './ApiResponse';
export declare class Client {
    requestId: string;
    exec?: () => Promise<string>;
    onCompleted?: (response: ApiResponse) => Promise<void>;
}
export declare class MyClientProcessor {
    private static _list;
    private _eventSource;
    private clients?;
    private clientsProcessor?;
    addClient(client: Client): void;
    getClient(requestId: string): Client | undefined;
    initialize(): void;
}
export declare class ClientsProcessor {
    onClientProcessingCompleted?: (requestId: string, responseId: string) => Promise<void>;
    constructor(clients: Clients);
}
export declare class Clients {
    onClientAdded?: (client: Client) => Promise<void>;
    static _list: Map<string, Client>;
    add: (client: Client) => void;
    remove: (requestId: string) => void;
    get: (requestId: string) => Client | undefined;
}
