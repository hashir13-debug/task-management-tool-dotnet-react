import { useEffect, useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import {
  CheckSquare,
  LayoutDashboard,
  ListTodo,
  PlusCircle,
  UserCircle,
  LogOut,
  Radio,
} from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { createTaskHubConnection } from '../services/signalRService';

export default function Layout() {
  const { user, token, logout } = useAuth();
  const navigate = useNavigate();
  const [liveConnected, setLiveConnected] = useState(false);
  const [liveToast, setLiveToast] = useState('');

  useEffect(() => {
    if (!token) return undefined;

    const connection = createTaskHubConnection(token);

    const notify = (msg) => {
      setLiveToast(msg);
      window.dispatchEvent(new CustomEvent('taskflow:refresh'));
      setTimeout(() => setLiveToast(''), 4000);
    };

    connection.on('TaskCreated', (task) => notify(`New task created: "${task.title}"`));
    connection.on('TaskUpdated', (task) => notify(`Task updated: "${task.title}" (${task.status})`));
    connection.on('TaskDeleted', () => notify('A task was removed'));
    connection.on('TasksImported', (info) => notify(`${info.count} task(s) imported`));

    connection
      .start()
      .then(() => setLiveConnected(true))
      .catch(() => setLiveConnected(false));

    connection.onreconnected(() => setLiveConnected(true));
    connection.onclose(() => setLiveConnected(false));

    return () => {
      connection.stop();
    };
  }, [token]);

  const handleLogout = () => {
    logout();
    navigate('/auth');
  };

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <div className="brand-icon">
            <CheckSquare size={22} />
          </div>
          <div>
            <h2>TaskFlow</h2>
            <small style={{ color: '#94a3b8', fontSize: '0.72rem' }}>
              {user?.role === 'Admin' ? 'Admin Workspace' : 'User Workspace'}
            </small>
          </div>
        </div>

        <nav className="nav-links">
          <NavLink to="/dashboard" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
            <LayoutDashboard size={18} />
            <span>Dashboard</span>
          </NavLink>
          <NavLink to="/tasks" end className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
            <ListTodo size={18} />
            <span>Task List</span>
          </NavLink>
          <NavLink to="/tasks/new" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
            <PlusCircle size={18} />
            <span>New Task</span>
          </NavLink>
          <NavLink to="/profile" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
            <UserCircle size={18} />
            <span>User Profile</span>
          </NavLink>
        </nav>

        <div className="sidebar-footer">
          <div className="live-pill">
            <span className={`live-dot ${liveConnected ? '' : 'offline'}`} />
            <Radio size={14} />
            <span>{liveConnected ? 'SignalR Live' : 'Realtime Offline'}</span>
          </div>
          <button type="button" className="nav-link" style={{ border: 'none', background: 'transparent', cursor: 'pointer', width: '100%' }} onClick={handleLogout}>
            <LogOut size={18} />
            <span>Logout</span>
          </button>
        </div>
      </aside>

      <main className="main-content">
        {liveToast && <div className="alert alert-info">{liveToast}</div>}
        <Outlet />
      </main>
    </div>
  );
}
