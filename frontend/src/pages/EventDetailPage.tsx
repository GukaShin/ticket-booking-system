import { useCallback, useEffect, useRef, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { api, ApiError } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { useSeatHub } from '../hooks/useSeatHub';
import SeatMap from '../components/SeatMap';
import Countdown from '../components/Countdown';
import type { EventDetailDto, ReserveSeatResponse, SeatDto, SeatUpdate, PaymentResponse } from '../types';

interface Held {
  reservationId: string;
  seatId: string;
  seatLabel: string;
  expiresAt: string;
  price: number;
}

export default function EventDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();

  const [event, setEvent] = useState<EventDetailDto | null>(null);
  const [seats, setSeats] = useState<SeatDto[]>([]);
  const [held, setHeld] = useState<Held | null>(null);
  const [paying, setPaying] = useState(false);
  const [toast, setToast] = useState<{ msg: string; err?: boolean } | null>(null);
  const heldRef = useRef<Held | null>(null);
  heldRef.current = held;

  const showToast = (msg: string, err = false) => {
    setToast({ msg, err });
    setTimeout(() => setToast(null), 3500);
  };

  useEffect(() => {
    if (!id) return;
    api<EventDetailDto>(`/api/events/${id}`)
      .then((e) => { setEvent(e); setSeats(e.seats); })
      .catch((e) => showToast((e as Error).message, true));
  }, [id]);

  const onSeatUpdate = useCallback((u: SeatUpdate) => {
    setSeats((prev) => prev.map((s) => (s.id === u.seatId ? { ...s, status: u.status, reservedUntil: u.reservedUntil ?? null } : s)));

    const current = heldRef.current;
    if (current && current.seatId === u.seatId) {
      if (u.status === 'Confirmed') {
        setPaying(false);
        setHeld(null);
        showToast('Payment successful — your seat is confirmed!');
      } else if (u.status === 'Available') {
        // Released by expiry or failed payment.
        setPaying(false);
        setHeld(null);
        showToast('Reservation released.', true);
      }
    }
  }, []);

  useSeatHub(id, onSeatUpdate);

  const reserve = async (seat: SeatDto) => {
    if (!user) { navigate('/login'); return; }
    if (held) { showToast('Finish your current reservation first.', true); return; }
    try {
      const r = await api<ReserveSeatResponse>(`/api/seats/${seat.id}/reserve`, { method: 'POST' });
      setHeld({
        reservationId: r.reservationId,
        seatId: r.seatId,
        seatLabel: `${seat.section}-${seat.row}${seat.number}`,
        expiresAt: r.expiresAt,
        price: r.price,
      });
    } catch (e) {
      const msg = e instanceof ApiError && e.status === 409 ? 'Seat just got taken — pick another.' : (e as Error).message;
      showToast(msg, true);
    }
  };

  const pay = async () => {
    if (!held) return;
    setPaying(true);
    try {
      const res = await api<PaymentResponse>('/api/payments', {
        method: 'POST',
        body: JSON.stringify({ reservationId: held.reservationId }),
      });
      if (res.status === 'Failed') {
        setPaying(false);
        showToast(res.message, true);
      }
      // Otherwise wait for the SignalR Confirmed/Available broadcast.
    } catch (e) {
      setPaying(false);
      showToast((e as Error).message, true);
    }
  };

  if (!event) return <p className="hint">Loading event...</p>;

  return (
    <>
      <button className="btn ghost" onClick={() => navigate('/')}>← All events</button>
      <h1 style={{ marginBottom: 4 }}>{event.name}</h1>
      <p className="hint">{event.venue} · {new Date(event.startsAt).toLocaleString()}</p>

      <div className="card" style={{ marginTop: 16 }}>
        <SeatMap seats={seats} mySeatId={held?.seatId} onSelect={reserve} />
      </div>

      {held && (
        <div className="modal-overlay">
          <div className="card modal">
            <h2 style={{ marginTop: 0 }}>Complete your purchase</h2>
            <p>Seat <strong>{held.seatLabel}</strong> · <strong>${held.price.toFixed(2)}</strong></p>
            <p className="hint">Reservation expires in</p>
            <Countdown
              expiresAt={held.expiresAt}
              onExpire={() => { setHeld(null); setPaying(false); showToast('Reservation expired.', true); }}
            />
            <div style={{ display: 'flex', gap: 10, marginTop: 20 }}>
              <button className="btn" style={{ flex: 1 }} disabled={paying} onClick={pay}>
                {paying ? 'Processing payment...' : 'Pay now (simulated)'}
              </button>
              <button className="btn ghost" disabled={paying} onClick={() => setHeld(null)}>Cancel</button>
            </div>
            <p className="hint" style={{ marginTop: 12 }}>
              Payment is processed asynchronously via RabbitMQ. Your seat confirms in real time.
            </p>
          </div>
        </div>
      )}

      {toast && <div className={`toast ${toast.err ? 'err' : ''}`}>{toast.msg}</div>}
    </>
  );
}
