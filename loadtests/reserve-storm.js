import http from 'k6/http';
import { check } from 'k6';
import { Counter } from 'k6/metrics';

// ---------------------------------------------------------------------------
// Reservation storm: thousands of virtual users fight over a tiny pool of seats.
// The system MUST never reserve a seat twice. We assert that the number of
// successful reservations never exceeds the number of seats in the pool.
// ---------------------------------------------------------------------------

const API = (__ENV.API_URL || 'http://localhost:5080').replace(/\/$/, '');
const VUS = parseInt(__ENV.VUS || '1200', 10);
const SEATS = parseInt(__ENV.SEATS || '20', 10);

const reservedTotal = new Counter('reserved_total');
const blockedTotal = new Counter('blocked_total');

// A 409 (seat taken) is a correct, expected outcome - not an HTTP failure.
http.setResponseCallback(http.expectedStatuses(200, 409));

export const options = {
  scenarios: {
    storm: {
      executor: 'ramping-vus',
      startVUs: 0,
      stages: [
        { duration: '10s', target: VUS },
        { duration: '20s', target: VUS },
      ],
    },
  },
  thresholds: {
    // The core guarantee: at most SEATS reservations can ever succeed (no double booking).
    reserved_total: [`count<=${SEATS}`],
    // With 409 marked as expected, only real errors (5xx / connection) count here.
    http_req_failed: ['rate<0.02'],
  },
};

export function setup() {
  // Admin logs in and creates a fresh event with a small, highly-contended seat pool.
  const login = http.post(`${API}/api/auth/login`, JSON.stringify({
    email: 'admin@ticket.local',
    password: 'Admin123!',
  }), { headers: { 'Content-Type': 'application/json' } });

  check(login, { 'admin login 200': (r) => r.status === 200 });
  const token = login.json('accessToken');
  const auth = { headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` } };

  const create = http.post(`${API}/api/events`, JSON.stringify({
    name: `Load Test ${Date.now()}`,
    description: 'k6 reservation storm',
    venue: 'Stress Arena',
    imageUrl: null,
    startsAt: new Date(Date.now() + 86400000).toISOString(),
    sections: 1,
    rowsPerSection: 1,
    seatsPerRow: SEATS,
    basePrice: 50,
  }), auth);
  check(create, { 'event created 201': (r) => r.status === 201 });
  const eventId = create.json('id');

  const seatsRes = http.get(`${API}/api/events/${eventId}/seats`);
  const seatIds = seatsRes.json().map((s) => s.id);

  return { token, eventId, seatIds };
}

export default function (data) {
  const auth = {
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${data.token}` },
  };

  // Each VU charges at a random seat in the contended pool.
  const seatId = data.seatIds[Math.floor(Math.random() * data.seatIds.length)];
  const res = http.post(`${API}/api/seats/${seatId}/reserve`, null, auth);

  if (res.status === 200) {
    reservedTotal.add(1);
  } else if (res.status === 409) {
    blockedTotal.add(1);
  }

  check(res, {
    'no double booking (200 or 409 only)': (r) => r.status === 200 || r.status === 409,
    'no server error': (r) => r.status < 500,
  });
}

export function teardown(data) {
  const seatsRes = http.get(`${API}/api/events/${data.eventId}/seats`);
  const seats = seatsRes.json();
  const reserved = seats.filter((s) => s.status === 'Reserved').length;
  console.log(`Seats held after storm: ${reserved}/${seats.length} (must be <= ${SEATS})`);
}
