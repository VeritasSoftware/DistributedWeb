import { v4 as uuidv4 } from 'uuid';
import { ApiResponse } from './ApiResponse';

export class Client {
    requestId: string = uuidv4();
    exec?: () => Promise<string>;
    onCompleted?: (response: ApiResponse) => Promise<void>;
}

export class MyClientProcessor {
    private static _list: Map<string, string> = new Map();

    // Open persistent connection to Express
    private _eventSource: EventSource = new EventSource('https://localhost:8080/events');

    private clients?: Clients;
    private clientsProcessor?: ClientsProcessor;

    addClient(client: Client) {
        this.clients!.add(client);
    }

    getClient(requestId: string) {
        return this.clients!.get(requestId);
    }

    initialize() : void {
        this.clients = new Clients();
        this.clientsProcessor = new ClientsProcessor(this.clients); 

        this._eventSource.onmessage = async (event) => {
            console.log("MyClientProcessor: received event from webhook");
            console.log("MyClientProcessor: data: ", event.data);
            const response = JSON.parse(event.data);            
            console.log("MyClientProcessor: response: ", response);
            console.log("MyClientProcessor: responseId: ", response.responseId);
            console.log("MyClientProcessor: _list: ", MyClientProcessor._list);
            const requestId = MyClientProcessor._list.get(response.responseId);
            console.log("MyClientProcessor: requestId: ", requestId);          
            const client = requestId ? this.getClient(requestId) : undefined;
            console.log("MyClientProcessor: requestId: ", requestId);
            if (client && client.onCompleted && requestId) {
                console.log(`MyClientProcessor: Response from http listener.`);
                console.log(`MyClientProcessor: Raising onCompleted event`);
                await client.onCompleted(response);
                console.log(`MyClientProcessor: Removing client`);
                this.clients!.remove(requestId);
                MyClientProcessor._list.delete(response.responseId);
            } else {
                console.warn(`MyClientProcessor: No client found for responseId: ${response.responseId}`);
            }
        };

        this.clientsProcessor.onClientProcessingCompleted = async (requestId: string, responseId: string) => {
            console.log(`MyClientProcessor: onClientProcessingCompleted event fired. requestId: ${requestId}, responseId: ${responseId}`);
            MyClientProcessor._list.set(responseId, requestId);            
            console.log(`MyClientProcessor: added to _list: `, MyClientProcessor._list);
        };
    }
}

export class ClientsProcessor {
    onClientProcessingCompleted?: (requestId:string, responseId:string) => Promise<void>;

    constructor(clients: Clients) {
        clients.onClientAdded = async (client: Client) => {
            console.log("ClientsProcessor: new Client received")
            if (client.exec) {
                try {
                    console.log("ClientsProcessor: calling exec")
                    const responseId = await client.exec();
                    if (this.onClientProcessingCompleted) {
                        console.log("ClientsProcessor: Firing onClientProcessingCompleted event")
                        await this.onClientProcessingCompleted(client.requestId, responseId);
                    }
                } catch (error) {
                    console.error(`Error executing client request ${client.requestId}:`, error);
                }
            }
        }
    }
}

export class Clients {
    onClientAdded?: (client: Client) => Promise<void>;
    public static _list: Map<string, Client> = new Map();

    add = (client: Client) => {
        console.log("Clients: Adding client");
        Clients._list.set(client.requestId, client);
        console.log("Clients: Added Client to list");
        console.log("Clients: _list: ", Clients._list);
        if (this.onClientAdded) {
            console.log("Clients: Firing onClientAdded event");
            this.onClientAdded(client);
        }
    }

    remove = (requestId: string) => {
        Clients._list.delete(requestId);
    }

    get = (requestId: string): Client | undefined => {
        return Clients._list.get(requestId);
    }
}