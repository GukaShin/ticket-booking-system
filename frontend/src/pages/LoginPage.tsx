import { useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState('admin@ticket.local');
  const [password, setPassword] = useState('Admin123!');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      await login(email, password);
      navigate('/');
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <form className="form card" onSubmit={submit}>
      <h2>Welcome back</h2>
      <div className="field">
        <label>Email</label>
        <input value={email} onChange={(e) => setEmail(e.target.value)} type="email" required />
      </div>
      <div className="field">
        <label>Password</label>
        <input value={password} onChange={(e) => setPassword(e.target.value)} type="password" required />
      </div>
      {error && <div className="error">{error}</div>}
      <button className="btn" disabled={loading} style={{ width: '100%' }}>
        {loading ? 'Signing in...' : 'Sign in'}
      </button>
      <p className="hint" style={{ marginTop: 14 }}>
        No account? <Link to="/register">Create one</Link><br />
        Demo: admin@ticket.local / Admin123! &nbsp;|&nbsp; user@ticket.local / User123!
      </p>
    </form>
  );
}
