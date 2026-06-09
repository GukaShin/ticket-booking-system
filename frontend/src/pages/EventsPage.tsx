import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api } from '../api/client';
import type { EventDto } from '../types';

export default function EventsPage() {
  const [events, setEvents] = useState<EventDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const navigate = useNavigate();

  useEffect(() => {
    api<EventDto[]>('/api/events')
      .then(setEvents)
      .catch((e) => setError((e as Error).message))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <p className="hint">Loading events...</p>;
  if (error) return <p className="error">{error}</p>;

  return (
    <>
      <h1>Upcoming Events</h1>
      <div className="grid events-grid">
        {events.map((ev) => (
          <div key={ev.id} className="card event-card" onClick={() => navigate(`/events/${ev.id}`)}>
            <h3>{ev.name}</h3>
            <p className="hint">{ev.venue} · {new Date(ev.startsAt).toLocaleDateString()}</p>
            <p style={{ minHeight: 40 }}>{ev.description}</p>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: 10 }}>
              <span className={`badge ${ev.availableSeats > 0 ? 'green' : 'muted'}`}>
                {ev.availableSeats} / {ev.totalSeats} available
              </span>
              <span className="btn ghost">View seats →</span>
            </div>
          </div>
        ))}
      </div>
    </>
  );
}
