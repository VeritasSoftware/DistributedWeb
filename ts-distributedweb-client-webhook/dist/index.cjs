"use strict";
var __create = Object.create;
var __defProp = Object.defineProperty;
var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
var __getOwnPropNames = Object.getOwnPropertyNames;
var __getProtoOf = Object.getPrototypeOf;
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
var __toESM = (mod, isNodeMode, target) => (target = mod != null ? __create(__getProtoOf(mod)) : {}, __copyProps(
  // If the importer is in node compatibility mode or this is not an ESM
  // file that has been converted to a CommonJS file using a Babel-
  // compatible transform (i.e. "__esModule" has not been set), then set
  // "default" to the CommonJS "module.exports" for node compatibility.
  isNodeMode || !mod || !mod.__esModule ? __defProp(target, "default", { value: mod, enumerable: true }) : target,
  mod
));
var __toCommonJS = (mod) => __copyProps(__defProp({}, "__esModule", { value: true }), mod);

// src/index.ts
var index_exports = {};
__export(index_exports, {
  ApiResponse: () => ApiResponse,
  HttpListener: () => HttpListener
});
module.exports = __toCommonJS(index_exports);

// src/ApiResponse.ts
var import_uuid = require("uuid");
var ApiResponse = class {
  responseId = (0, import_uuid.v4)();
  response;
};

// src/HttpListener.ts
var import_fs = __toESM(require("fs"), 1);
var import_https = __toESM(require("https"), 1);
var import_express = __toESM(require("express"), 1);
var import_cors = __toESM(require("cors"), 1);
var HttpListener = class {
  options;
  app = (0, import_express.default)();
  onReceived;
  constructor(options) {
    this.options = options;
    this.app.use(import_express.default.json());
    this.app.use((0, import_cors.default)());
    let clients = [];
    this.app.get("/events", (req, res) => {
      res.setHeader("Content-Type", "text/event-stream");
      res.setHeader("Cache-Control", "no-cache");
      res.setHeader("Connection", "keep-alive");
      res.flushHeaders();
      res.write(": connected\n\n");
      clients.push(res);
      req.on("close", () => {
        clients = clients.filter((client) => client !== res);
      });
    });
    let sendToReact = (data) => {
      clients.forEach((client) => {
        client.write(`data: ${JSON.stringify(data)}

`);
      });
    };
    this.app.post(options.webhookPath ?? "/webhook", (req, res) => {
      try {
        const response = req.body;
        console.log("Received data:", response.response);
        sendToReact(response.response);
        return res.status(200).json({ message: "Data received successfully" });
      } catch (err) {
        console.error("Error handling POST request:", err);
        return res.status(500).json({ error: "Internal server error" });
      }
    });
  }
  /**
   * Starts the HTTPS server
   */
  start() {
    try {
      const httpsOptions = {
        key: import_fs.default.readFileSync(this.options.tlsKeyPath),
        cert: import_fs.default.readFileSync(this.options.tlsCertPath)
      };
      let server = import_https.default.createServer(httpsOptions, this.app);
      server.listen(this.options.port, () => {
        console.log(`\u2705 HTTPS Webhook server listening on port ${this.options.port}`);
        console.log(`\u{1F4E1} Webhook endpoint: https://localhost:${this.options.port}${this.options.webhookPath}`);
      });
    } catch (err) {
      console.error("Failed to start server:", err);
    }
  }
};
// Annotate the CommonJS export names for ESM import in node:
0 && (module.exports = {
  ApiResponse,
  HttpListener
});
