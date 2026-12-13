import React, { useEffect, useState } from 'react';
import { v4 as uuidv4 } from 'uuid';

import {Client, MyClientProcessor} from 'ts-distributedweb-client';

import { getWeatherForecast } from '../services/weatherService';
import { eventSource } from '../globals';

export const WeatherForecast: React.FC = () => {
  const [forecast, setForecast] = useState<[{
    date: string;
    temperatureC: number;
    temperatureF: number;
    summary: string;
  }] | null>(null);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  let myClientProcessor: MyClientProcessor = new MyClientProcessor();

  myClientProcessor.initialize(eventSource);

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

  if (loading) return "<div>Loading...</div>";
  if (error) return "<div>Error: {error}</div>";
  if (!forecast) return "<div>No weather data</div>";

  return (
    <div style={{ padding: '20px', fontFamily: 'sans-serif' }} className="container"> 
      <h2>Weather Forecast</h2>
      <div className='row'>
        <React.Fragment>
            <div className='col-3'>
              <p><strong>Date</strong></p>
            </div>
            <div className='col-3'>
              <p><strong>Temperature °C</strong></p>
            </div>
            <div className='col-3'>
              <p><strong>Temperature °F</strong></p>
            </div>
            <div className='col-3'>
              <p><strong>Summary</strong></p>
            </div>                                                
        </React.Fragment>
      </div>
      {forecast.map((f, index) => (
        <div className='row'>
        <React.Fragment key={index}>
            <div className='col-3'>
              <p>{f.date}</p>
            </div>
            <div className='col-3'>
              <p>{f.temperatureC}</p>
            </div>
            <div className='col-3'>
              <p>{f.temperatureF}</p>
            </div>
            <div className='col-3'>
              <p>{f.summary}</p>
            </div>                                                
        </React.Fragment>
        </div>          
      ))}       
    </div>
  );
};

export default WeatherForecast;
