import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export default function Navbar() {
  const { user, isAdmin, logout } = useAuth();
  const navigate = useNavigate();

  return (
    <nav className="navbar">
      <NavLink to="/" className="brand">Ticket<span>Wave</span></NavLink>
      <NavLink to="/" end>Events</NavLink>
      {user && <NavLink to="/reservations">My Tickets</NavLink>}
      {isAdmin && <NavLink to="/admin">Admin</NavLink>}
      <span className="spacer" />
      {user ? (
        <>
          <span className="hint">{user.fullName || user.email} ({user.role})</span>
          <button className="btn ghost" onClick={() => { logout(); navigate('/login'); }}>Logout</button>
        </>
      ) : (
        <>
          <NavLink to="/login">Login</NavLink>
          <NavLink to="/register" className="btn">Sign up</NavLink>
        </>
      )}
    </nav>
  );
}
