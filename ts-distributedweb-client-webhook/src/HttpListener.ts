import fs from "fs";
import https from "https";
import express, { Request, Response } from "express";
import { ApiResponse } from "./ApiResponse";
import cors from 'cors';

/**
 * Configuration options for the webhook server
 */
export interface HttpListenerOptions {
    port?: number; // Defaults to 8080
    tlsKeyPath: string; // Path to TLS private key
    tlsCertPath: string; // Path to TLS certificate
    webhookPath: string; // Defaults to "/webhook"
}

/**
 * HttpListener class - creates an HTTPS server listening for webhook events
 */
export class HttpListener {
    private options: HttpListenerOptions;
    readonly app: express.Application = express();

    onReceived?: (response: ApiResponse) => Promise<void>;

    constructor(options: HttpListenerOptions) {
        this.options = options;            
        this.app.use(express.json());
        this.app.use(cors());

        let clients:any[] = [];

        this.app.get('/events', (req, res) => {
            res.setHeader('Content-Type', 'text/event-stream');
            res.setHeader('Cache-Control', 'no-cache');
            res.setHeader('Connection', 'keep-alive');

            res.flushHeaders(); 

            res.write(': connected\n\n'); 
          
            clients.push(res);
          
            // Clean up when the user closes the React tab
            req.on('close', () => {
              clients = clients.filter((client) => client !== res);
            });
          });

          let sendToReact = (data : ApiResponse) => {
            clients.forEach((client) => {
              client.write(`data: ${JSON.stringify(data)}\n\n`);
            });
          }

          this.app.post(options.webhookPath ?? "/webhook", (req: Request, res: Response) => {
            try {                
                const response: ApiResponse = req.body;
                console.log('Received data:', response.response);
        
                sendToReact(response.response);
        
                return res.status(200).json({ message: 'Data received successfully' });
            } catch (err) {
                console.error('Error handling POST request:', err);
                return res.status(500).json({ error: 'Internal server error' });
            }
        });
    }    

    /**
     * Starts the HTTPS server
     */
    public start(): void {
        try {
            const httpsOptions = {
                key: fs.readFileSync(this.options.tlsKeyPath),
                cert: fs.readFileSync(this.options.tlsCertPath),
            };
            let server: any = https.createServer(httpsOptions, this.app);
            
            server.listen(this.options.port, () => {
                console.log(`✅ HTTPS Webhook server listening on port ${this.options.port}`);
                console.log(`📡 Webhook endpoint: https://localhost:${this.options.port}${this.options.webhookPath}`);
            });
        } catch (err) {
            console.error("Failed to start server:", err);
        }
    }
}