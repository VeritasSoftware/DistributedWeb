/// <reference types="node" />
import axios from 'axios';

export const WEATHER_API_URL = 'https://localhost:7062/weatherforecast';

export const getWeatherForecast = async (): Promise<string> => {
  var res =  await axios.get(WEATHER_API_URL);
  return res.data;
};