import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class WeatherService {

  private http = inject(HttpClient);
  private apiUrl = 'https://localhost:7062/weatherforecast';
  
  constructor() { }

  async getWeatherForecast() : Promise<string> {
    return await firstValueFrom(this.http.get<string>(this.apiUrl));
  }
}
