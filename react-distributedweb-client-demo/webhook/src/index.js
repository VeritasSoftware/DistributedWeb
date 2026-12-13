import { HttpListener } from 'ts-distributedweb-client-webhook';

import path from "path";
import { fileURLToPath } from "url";

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

let _webhook;

function initializeLibrary() {
    console.log("Library initialized on startup!");
    var options = {
        port: 8080,
        tlsKeyPath: path.resolve(__dirname, "../../certs/localhost-key.pem"),
        tlsCertPath: path.resolve(__dirname, "../../certs/localhost.pem"),
        webhookPath: "/webhook"
      };

    _webhook = new HttpListener(options);

    _webhook.start();
  }
  
  // Runs immediately when imported by another project
  initializeLibrary();