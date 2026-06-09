import { useEffect, useRef } from 'react';
import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr';
import { API_URL, getAuth } from '../api/client';
import type { SeatUpdate } from '../types';

export function useSeatHub(eventId: string | undefined, onUpdate: (update: SeatUpdate) => void) {
  const handlerRef = useRef(onUpdate);
  handlerRef.current = onUpdate;

  useEffect(() => {
    if (!eventId) return;

    const connection: HubConnection = new HubConnectionBuilder()
      .withUrl(`${API_URL}/hubs/seats`, {
        accessTokenFactory: () => getAuth()?.accessToken || '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('SeatUpdated', (update: SeatUpdate) => handlerRef.current(update));

    let active = true;
    connection
      .start()
      .then(() => {
        if (active) return connection.invoke('JoinEvent', eventId);
      })
      .catch((err) => console.error('SignalR connection failed', err));

    return () => {
      active = false;
      connection.stop().catch(() => undefined);
    };
  }, [eventId]);
}
