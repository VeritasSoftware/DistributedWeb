// src/ApiResponse.ts
import { v4 as uuidv4 } from "uuid";
var ApiResponse = class {
  responseId = uuidv4();
  response;
};

// src/HttpListener.ts
import fs from "fs";
import https from "https";
import express from "express";
import cors from "cors";
var HttpListener = class {
  options;
  app = express();
  onReceived;
  constructor(options) {
    this.options = options;
    this.app.use(express.json());
    this.app.use(cors());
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
        key: fs.readFileSync(this.options.tlsKeyPath),
        cert: fs.readFileSync(this.options.tlsCertPath)
      };
      let server = https.createServer(httpsOptions, this.app);
      server.listen(this.options.port, () => {
        console.log(`\u2705 HTTPS Webhook server listening on port ${this.options.port}`);
        console.log(`\u{1F4E1} Webhook endpoint: https://localhost:${this.options.port}${this.options.webhookPath}`);
      });
    } catch (err) {
      console.error("Failed to start server:", err);
    }
  }
};
export {
  ApiResponse,
  HttpListener
};
