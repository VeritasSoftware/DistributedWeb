# Distributed Web Client SDK (`ts-distributedweb-client`)

`ts-distributedweb-client` is the client library for the **Distributed Web Architecture**, supporting both **ReactJS** and **Angular** applications. It enables your frontend clients to make asynchronous, non-blocking requests to a distributed web API and receive real-time processing results via Webhooks / Server-Sent Events (SSE).

## Architecture

### ReactJS

![ReactJS](../Images/ReactJS.png?raw=true)

### Angular

![Angular](../Images/Angular.png?raw=true)

---

## 🌟 How It Works

1. **Non-Blocking Request**: The client initiates a request with a unique `requestId` via `MyClientProcessor`.
2. **Independent Processing**: The API offloads heavy processing to a separate processing instance, freeing up server throughput.
3. **Real-Time Notification**: Once processed, the result is sent to a webhook server and pushed back to the client via Server-Sent Events (SSE) / Webhooks.
4. **Automatic Correlation**: `ts-distributedweb-client` correlates incoming webhook responses with pending client requests using the `requestId` and triggers the `onCompleted` callback.

---

## 📦 Installation

Install the core client library in your frontend project:

```bash
npm install ts-distributedweb-client
```

For the webhook server receiver companion package:

```bash
npm install ts-distributedweb-client-webhook
```

---

## ⚛️ ReactJS Integration

### 1. Configure Global Event Source
```typescript
// src/globals.ts
export const eventSource = new EventSource('https://localhost:8080/webhook/stream');
```

### 2. Implement in a React Component
```typescript
import React, { useEffect, useState } from 'react';
import { Client, MyClientProcessor } from 'ts-distributedweb-client';
import { v4 as uuidv4 } from 'uuid';

import { getWeatherForecast } from '../services/weatherService';
import { eventSource } from '../globals';

let myClientProcessor: MyClientProcessor = new MyClientProcessor();
myClientProcessor.initialize(eventSource);

export default function WeatherComponent() {
    const [forecast, setForecast] = useState<any[]>([]);
    const [loading, setLoading] = useState<boolean>(true);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        const fetchWeather = async () => {
            try {
                let requestId: string = uuidv4();

                let client: Client = {
                    requestId: requestId,
                    exec: async () => {
                        const res = await getWeatherForecast();
                        return res;
                    },
                    onCompleted: async (data: any) => {
                        console.log("Webhook data: ", data);
                        console.log("Webhook response: ", data.response);
                        setForecast(data.response);
                    }
                };

                myClientProcessor.addClient(client);      
            } catch (err) {
                setError(err instanceof Error ? err.message : 'Failed to fetch weather data');
            } finally {
                setLoading(false);
            }
        };

        fetchWeather();
    }, []);

    if (loading) return <div>Loading weather forecast...</div>;
    if (error) return <div>Error: {error}</div>;

    return (
        <div>
            <h2>Weather Forecast (React - Distributed Web)</h2>
            <ul>
                {forecast.map((item, index) => (
                    <li key={index}>
                        {item.date}: {item.temperatureC}°C ({item.summary})
                    </li>
                ))}
            </ul>
        </div>
    );
}
```

---

## 🅰️ Angular Integration

### 1. Configure Global Event Source
```typescript
// src/globals.ts
export const eventSource = typeof window !== 'undefined' ? new EventSource('https://localhost:8080/webhook/stream') : null;
```

### 2. Implement in an Angular Component
```typescript
import { Component, OnInit, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { signal } from '@angular/core';
import { Client, MyClientProcessor } from 'ts-distributedweb-client';
import { v4 as uuidv4 } from 'uuid';

import { WeatherForecast } from '../../models/WeatherForecast';
import { WeatherService } from '../../services/weather-service.service';
import { eventSource } from '../../globals';

@Component({
  selector: 'app-weather',
  templateUrl: './weather.component.html',
  styleUrls: ['./weather.component.css']
})
export class WeatherComponent implements OnInit {
  private platformId = inject(PLATFORM_ID);
  private weatherService = inject(WeatherService);

  forecast = signal<WeatherForecast[]>([]);
  myClientProcessor?: MyClientProcessor;

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId) && eventSource) {
      this.myClientProcessor = new MyClientProcessor();
      this.myClientProcessor.initialize(eventSource);
    }  
    
    try {
      let requestId: string = uuidv4();

      let client: Client = {
        requestId: requestId,
        exec: async () => {
          const res = await this.weatherService.getWeatherForecast();
          return res;
        },
        onCompleted: async (data: any) => {
          console.log("Webhook data: ", data);
          console.log("Webhook response: ", data.response);
          this.forecast.set(data.response);
        }
      };

      if (this.myClientProcessor) {
        this.myClientProcessor.addClient(client);      
      }
    } catch (err) {
      console.log('Failed to fetch weather data', err);
    }
  }
}
```

---

## 💡 Advantages

- **Non-Blocking UI**: The client does not block or wait synchronously for server processing.
- **Concurrent Requests**: Handle multiple concurrent requests smoothly.
- **Framework Agnostic Core**: Powered by `ts-distributedweb-client` with native bindings for ReactJS and Angular.

---

## 📚 API Reference

### `Client` Interface
```typescript
export interface Client {
    requestId: string;
    exec: () => Promise<any>;
    onCompleted: (response: any) => Promise<void>;
}
```

### `MyClientProcessor`
- `initialize(eventSource: EventSource)`: Connects the processor to the SSE/Webhook event stream.
- `addClient(client: Client)`: Registers and executes a new distributed request workflow.

---

## Usage

### ReactJS app

![ReactJS](../Images/ReactJSClient.png?raw=true)

[Demo](../react-distributedweb-client-demo?raw=true)

## Angular app

![Angular](../Images/AngularClient.png?raw=true)

[Demo](../angular-distributedweb-client-demo?raw=true)

## 📄 License

MIT License. See [LICENSE](LICENSE) for details.
