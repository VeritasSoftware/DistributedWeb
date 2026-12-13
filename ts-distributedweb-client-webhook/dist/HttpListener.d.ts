import express from "express";
import { ApiResponse } from "./ApiResponse";
/**
 * Configuration options for the webhook server
 */
export interface HttpListenerOptions {
    port?: number;
    tlsKeyPath: string;
    tlsCertPath: string;
    webhookPath: string;
}
/**
 * HttpListener class - creates an HTTPS server listening for webhook events
 */
export declare class HttpListener {
    private options;
    readonly app: express.Application;
    onReceived?: (response: ApiResponse) => Promise<void>;
    constructor(options: HttpListenerOptions);
    /**
     * Starts the HTTPS server
     */
    start(): void;
}
