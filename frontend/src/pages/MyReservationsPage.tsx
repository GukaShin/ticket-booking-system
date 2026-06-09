import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { ReservationDto } from '../types';

const statusColor: Record<string, string> = {
  Active: 'var(--amber)',
  Confirmed: 'var(--green)',
  Expired: 'var(--muted)',
  Cancelled: 'var(--red)',
};

export default function MyReservationsPage() {
  const [items, setItems] = useState<ReservationDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api<ReservationDto[]>('/api/reservations/me')
      .then(setItems)
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <p className="hint">Loading...</p>;

  return (
    <>
      <h1>My Tickets & Reservations</h1>
      {items.length === 0 && <p className="hint">No reservations yet. Browse events to book a seat.</p>}
      <div className="grid" style={{ gridTemplateColumns: 'repeat(auto-fill, minmax(280px, 1fr))' }}>
        {items.map((r) => (
          <div key={r.id} className="card">
            <h3 style={{ margin: '0 0 6px' }}>{r.eventName}</h3>
            <p className="hint">Seat {r.seatLabel} · ${r.price.toFixed(2)}</p>
            <span className="badge" style={{ background: 'rgba(255,255,255,0.06)', color: statusColor[r.status] }}>
              {r.status}
            </span>
          </div>
        ))}
      </div>
    </>
  );
}
