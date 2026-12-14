import { Routes } from '@angular/router';
import { WeatherForecastComponent } from '../components/weather-forecast/weather-forecast.component';
import { AppComponent } from './app.component';

export const routes: Routes = [
  { path: '', redirectTo: 'forecast', pathMatch: 'full' },
  { path: 'forecast', component: WeatherForecastComponent },
];
