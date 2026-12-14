export const eventSource = typeof window !== 'undefined' 
  ? new EventSource('https://localhost:8080/events') 
  : null;