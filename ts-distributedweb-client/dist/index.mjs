// src/ApiResponse.ts
import { v4 as uuidv4 } from "uuid";
var ApiResponse = class {
  responseId = uuidv4();
  response;
};

// src/Client.ts
import { v4 as uuidv42 } from "uuid";
var Client = class {
  requestId = uuidv42();
  exec;
  onCompleted;
};
var MyClientProcessor = class _MyClientProcessor {
  static _list = /* @__PURE__ */ new Map();
  // Open persistent connection to Express
  _eventSource = new EventSource("https://localhost:8080/events");
  clients;
  clientsProcessor;
  addClient(client) {
    this.clients.add(client);
  }
  getClient(requestId) {
    return this.clients.get(requestId);
  }
  initialize() {
    this.clients = new Clients();
    this.clientsProcessor = new ClientsProcessor(this.clients);
    this._eventSource.onmessage = async (event) => {
      console.log("MyClientProcessor: received event from webhook");
      console.log("MyClientProcessor: data: ", event.data);
      const response = JSON.parse(event.data);
      console.log("MyClientProcessor: response: ", response);
      console.log("MyClientProcessor: responseId: ", response.responseId);
      console.log("MyClientProcessor: _list: ", _MyClientProcessor._list);
      const requestId = _MyClientProcessor._list.get(response.responseId);
      console.log("MyClientProcessor: requestId: ", requestId);
      const client = requestId ? this.getClient(requestId) : void 0;
      console.log("MyClientProcessor: requestId: ", requestId);
      if (client && client.onCompleted && requestId) {
        console.log(`MyClientProcessor: Response from http listener.`);
        console.log(`MyClientProcessor: Raising onCompleted event`);
        await client.onCompleted(response);
        console.log(`MyClientProcessor: Removing client`);
        this.clients.remove(requestId);
        _MyClientProcessor._list.delete(response.responseId);
      } else {
        console.warn(`MyClientProcessor: No client found for responseId: ${response.responseId}`);
      }
    };
    this.clientsProcessor.onClientProcessingCompleted = async (requestId, responseId) => {
      console.log(`MyClientProcessor: onClientProcessingCompleted event fired. requestId: ${requestId}, responseId: ${responseId}`);
      _MyClientProcessor._list.set(responseId, requestId);
      console.log(`MyClientProcessor: added to _list: `, _MyClientProcessor._list);
    };
  }
};
var ClientsProcessor = class {
  onClientProcessingCompleted;
  constructor(clients) {
    clients.onClientAdded = async (client) => {
      console.log("ClientsProcessor: new Client received");
      if (client.exec) {
        try {
          console.log("ClientsProcessor: calling exec");
          const responseId = await client.exec();
          if (this.onClientProcessingCompleted) {
            console.log("ClientsProcessor: Firing onClientProcessingCompleted event");
            await this.onClientProcessingCompleted(client.requestId, responseId);
          }
        } catch (error) {
          console.error(`Error executing client request ${client.requestId}:`, error);
        }
      }
    };
  }
};
var Clients = class _Clients {
  onClientAdded;
  static _list = /* @__PURE__ */ new Map();
  add = (client) => {
    console.log("Clients: Adding client");
    _Clients._list.set(client.requestId, client);
    console.log("Clients: Added Client to list");
    console.log("Clients: _list: ", _Clients._list);
    if (this.onClientAdded) {
      console.log("Clients: Firing onClientAdded event");
      this.onClientAdded(client);
    }
  };
  remove = (requestId) => {
    _Clients._list.delete(requestId);
  };
  get = (requestId) => {
    return _Clients._list.get(requestId);
  };
};
export {
  ApiResponse,
  Client,
  Clients,
  ClientsProcessor,
  MyClientProcessor
};
