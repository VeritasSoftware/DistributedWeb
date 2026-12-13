import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import 'bootstrap/dist/css/bootstrap.min.css';
import App from './App.tsx';

import { Buffer } from 'buffer';
window.Buffer = window.Buffer || Buffer;
window.process = window.process || ({
  env: {},
  argv: [],
  version: '',
} as any);

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App></App>
  </StrictMode>
)