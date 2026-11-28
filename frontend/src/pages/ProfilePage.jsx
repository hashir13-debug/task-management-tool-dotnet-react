import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { LogOut, Mail, Shield, Calendar, UserCircle } from 'lucide-react';
import { useAuth } from '../context/AuthContext';

export default function ProfilePage() {
  const { user, refreshProfile, logout } = useAuth();
  const navigate = useNavigate();
  const [profile, setProfile] = useState(user);
  const [error, setError] = useState('');

  useEffect(() => {
    refreshProfile()
      .then(setProfile)
      .catch(() => setError('Could not refresh profile from server. Showing cached info.'));
  }, [refreshProfile]);

  const handleLogout = () => {
    logout();
    navigate('/auth');
  };

  return (
    <div>
      <div className="page-header">
        <div>
          <h1>User Profile</h1>
          <p className="page-subtitle">Your account information and session controls</p>
        </div>
        <button type="button" className="btn btn-danger" onClick={handleLogout}>
          <LogOut size={16} /> Logout
        </button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <div className="card" style={{ maxWidth: 640 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 16, marginBottom: 24 }}>
          <div
            style={{
              width: 64,
              height: 64,
              borderRadius: '50%',
              background: 'var(--primary-soft)',
              color: 'var(--primary)',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
            }}
          >
            <UserCircle size={38} />
          </div>
          <div>
            <h2 style={{ fontSize: '1.25rem' }}>{profile?.fullName}</h2>
            <span className="badge badge-inprogress">{profile?.role}</span>
          </div>
        </div>

        <div className="form-grid" style={{ paddingTop: 20, borderTop: '1px solid var(--border)' }}>
          <div>
            <small className="stat-label" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <Mail size={14} /> Email Address
            </small>
            <div style={{ fontWeight: 600, marginTop: 4 }}>{profile?.email}</div>
          </div>

          <div>
            <small className="stat-label" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <Shield size={14} /> Access Role
            </small>
            <div style={{ fontWeight: 600, marginTop: 4 }}>{profile?.role}</div>
          </div>

          <div>
            <small className="stat-label" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <Calendar size={14} /> Member Since
            </small>
            <div style={{ fontWeight: 600, marginTop: 4 }}>
              {profile?.createdAt ? new Date(profile.createdAt).toLocaleDateString() : '—'}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
