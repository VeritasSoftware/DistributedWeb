import { Component, inject, PLATFORM_ID, signal  } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

import { v4 as uuidv4 } from 'uuid';

import { Client, MyClientProcessor } from 'ts-distributedweb-client';

import { WeatherForecast } from '../../models/WeatherForecast'
import { WeatherService } from '../../services/weather-service.service';
import { eventSource } from '../../globals';

@Component({
  selector: 'app-weather-forecast',
  imports: [],
  templateUrl: './weather-forecast.component.html',
  styleUrl: './weather-forecast.component.css'
})
export class WeatherForecastComponent {
  private platformId = inject(PLATFORM_ID);
  private weatherService = inject(WeatherService);

  forecast = signal<WeatherForecast[]>([]);

  myClientProcessor?: MyClientProcessor

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId) && eventSource) {
      this.myClientProcessor = new MyClientProcessor();
      this.myClientProcessor.initialize(eventSource);
    }  

    // this.myClientProcessor = new MyClientProcessor();
    // this.myClientProcessor.initialize(eventSource!);
    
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
          console.log("<WeatherForecast[]>data.response", <WeatherForecast[]>data.response)
          //this.forecast = <WeatherForecast[]>data.response;

          this.forecast.set(data.response);
        }
      };

      if (this.myClientProcessor)
        this.myClientProcessor.addClient(client);      
    } catch (err) {
      console.log('Failed to fetch weather data', err);
    } finally {
    }
  }
}
