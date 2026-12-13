"use strict";
var __defProp = Object.defineProperty;
var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
var __getOwnPropNames = Object.getOwnPropertyNames;
var __hasOwnProp = Object.prototype.hasOwnProperty;
var __export = (target, all) => {
  for (var name in all)
    __defProp(target, name, { get: all[name], enumerable: true });
};
var __copyProps = (to, from, except, desc) => {
  if (from && typeof from === "object" || typeof from === "function") {
    for (let key of __getOwnPropNames(from))
      if (!__hasOwnProp.call(to, key) && key !== except)
        __defProp(to, key, { get: () => from[key], enumerable: !(desc = __getOwnPropDesc(from, key)) || desc.enumerable });
  }
  return to;
};
var __toCommonJS = (mod) => __copyProps(__defProp({}, "__esModule", { value: true }), mod);

// src/index.ts
var index_exports = {};
__export(index_exports, {
  ApiResponse: () => ApiResponse,
  Client: () => Client,
  Clients: () => Clients,
  ClientsProcessor: () => ClientsProcessor,
  MyClientProcessor: () => MyClientProcessor
});
module.exports = __toCommonJS(index_exports);

// src/ApiResponse.ts
var import_uuid = require("uuid");
var ApiResponse = class {
  responseId = (0, import_uuid.v4)();
  response;
};

// src/Client.ts
var import_uuid2 = require("uuid");
var Client = class {
  requestId = (0, import_uuid2.v4)();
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
// Annotate the CommonJS export names for ESM import in node:
0 && (module.exports = {
  ApiResponse,
  Client,
  Clients,
  ClientsProcessor,
  MyClientProcessor
});
