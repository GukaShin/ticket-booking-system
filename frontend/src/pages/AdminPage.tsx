import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { AdminStatsDto } from '../types';

export default function AdminPage() {
  const [stats, setStats] = useState<AdminStatsDto | null>(null);
  const [error, setError] = useState('');

  const load = () => api<AdminStatsDto>('/api/admin/stats').then(setStats).catch((e) => setError((e as Error).message));

  useEffect(() => {
    load();
    const id = setInterval(load, 3000);
    return () => clearInterval(id);
  }, []);

  if (error) return <p className="error">{error}</p>;
  if (!stats) return <p className="hint">Loading dashboard...</p>;

  const cards: { label: string; num: string | number; color?: string }[] = [
    { label: 'Total API Requests', num: stats.totalRequests.toLocaleString() },
    { label: 'Double-bookings Blocked', num: stats.doubleBookingAttemptsBlocked.toLocaleString(), color: 'var(--red)' },
    { label: 'Tickets Sold', num: stats.ticketsSold, color: 'var(--green)' },
    { label: 'Revenue', num: `$${stats.totalRevenue.toLocaleString()}`, color: 'var(--green)' },
    { label: 'Active Reservations', num: stats.activeReservations, color: 'var(--amber)' },
    { label: 'Users', num: stats.totalUsers },
  ];

  return (
    <>
      <h1>Admin Dashboard</h1>
      <p className="hint">Live metrics · refreshes every 3s</p>

      <div className="grid stat-grid" style={{ marginBottom: 24 }}>
        {cards.map((c) => (
          <div key={c.label} className="card stat">
            <div className="num" style={{ color: c.color }}>{c.num}</div>
            <div className="label">{c.label}</div>
          </div>
        ))}
      </div>

      <div className="card">
        <h3 style={{ marginTop: 0 }}>Seat Inventory</h3>
        <table className="stats">
          <tbody>
            <tr><td>Total seats</td><td>{stats.totalSeats}</td></tr>
            <tr><td>Available</td><td style={{ color: '#38bdf8' }}>{stats.availableSeats}</td></tr>
            <tr><td>Reserved (held)</td><td style={{ color: 'var(--amber)' }}>{stats.reservedSeats}</td></tr>
            <tr><td>Confirmed (sold)</td><td style={{ color: 'var(--green)' }}>{stats.confirmedSeats}</td></tr>
            <tr><td>Events</td><td>{stats.totalEvents}</td></tr>
          </tbody>
        </table>
      </div>
    </>
  );
}
