import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Stethoscope } from 'lucide-react';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';

export const LoginPage: React.FC = () => {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [emailOrUserName, setEmailOrUserName] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError(null);
    try {
      await login(emailOrUserName, password);
      navigate('/');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="login-page">
      <div className="card login-card">
        <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem', marginBottom: '1rem' }}>
          <Stethoscope size={26} color="#0f766e" />
          <div>
            <h1 style={{ margin: 0, fontSize: '1.25rem' }}>Dental Clinic Management</h1>
            <div style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>DEPI Graduation Project — Sign In</div>
          </div>
        </div>

        {error && <div className="error-banner">{error}</div>}

        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
          <div>
            <label className="field-label" htmlFor="login-user">Email or Username</label>
            <input
              id="login-user"
              className="input"
              required
              value={emailOrUserName}
              onChange={(e) => setEmailOrUserName(e.target.value)}
            />
          </div>
          <div>
            <label className="field-label" htmlFor="login-pass">Password</label>
            <input
              id="login-pass"
              type="password"
              className="input"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </div>
          <button type="submit" className="btn btn-primary" disabled={loading}>
            {loading ? 'Signing in...' : 'Sign In'}
          </button>
        </form>
      </div>
    </div>
  );
};
