export type SeatStatus = 'Available' | 'Reserved' | 'Confirmed';

export interface AuthResponse {
  userId: string;
  email: string;
  fullName: string;
  role: string;
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAt: string;
}

export interface EventDto {
  id: string;
  name: string;
  description: string;
  venue: string;
  imageUrl?: string | null;
  startsAt: string;
  totalSeats: number;
  availableSeats: number;
}

export interface SeatDto {
  id: string;
  section: string;
  row: string;
  number: number;
  price: number;
  status: SeatStatus;
  reservedUntil?: string | null;
}

export interface EventDetailDto {
  id: string;
  name: string;
  description: string;
  venue: string;
  imageUrl?: string | null;
  startsAt: string;
  seats: SeatDto[];
}

export interface ReserveSeatResponse {
  reservationId: string;
  seatId: string;
  expiresAt: string;
  price: number;
}

export interface ReservationDto {
  id: string;
  seatId: string;
  eventId: string;
  eventName: string;
  seatLabel: string;
  price: number;
  status: 'Active' | 'Expired' | 'Confirmed' | 'Cancelled';
  expiresAt: string;
}

export interface PaymentResponse {
  paymentId: string;
  reservationId: string;
  status: 'Pending' | 'Succeeded' | 'Failed';
  message: string;
}

export interface AdminStatsDto {
  totalRequests: number;
  totalUsers: number;
  totalEvents: number;
  totalSeats: number;
  availableSeats: number;
  reservedSeats: number;
  confirmedSeats: number;
  activeReservations: number;
  ticketsSold: number;
  totalRevenue: number;
  doubleBookingAttemptsBlocked: number;
}

export interface SeatUpdate {
  eventId: string;
  seatId: string;
  status: SeatStatus;
  reservedUntil?: string | null;
}
