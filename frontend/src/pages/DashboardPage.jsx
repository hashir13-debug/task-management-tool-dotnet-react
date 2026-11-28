import { useEffect, useState, useCallback } from 'react';
import { Link } from 'react-router-dom';
import { CheckCircle2, Clock, Loader2, ListChecks, Plus, AlertTriangle } from 'lucide-react';
import { taskService } from '../services/taskService';
import { useAuth } from '../context/AuthContext';
import { PriorityBadge, StatusBadge } from '../components/Badges';

export default function DashboardPage() {
  const { user, isAdmin } = useAuth();
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadStats = useCallback(async () => {
    try {
      setError('');
      const data = await taskService.getDashboardStats();
      setStats(data);
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to load dashboard metrics.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadStats();
    const handler = () => loadStats();
    window.addEventListener('taskflow:refresh', handler);
    return () => window.removeEventListener('taskflow:refresh', handler);
  }, [loadStats]);

  if (loading) {
    return <div className="card">Loading dashboard metrics...</div>;
  }

  return (
    <div>
      <div className="page-header">
        <div>
          <h1>Welcome back, {user?.fullName || 'User'}</h1>
          <p className="page-subtitle">
            {isAdmin
              ? 'Admin Overview — Showing task counts across all users'
              : 'Personal Overview — Showing your assigned & created tasks'}
          </p>
        </div>
        <Link to="/tasks/new" className="btn btn-primary">
          <Plus size={18} />
          <span>New Task</span>
        </Link>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {stats && (
        <>
          <div className="stats-grid">
            <div className="card stat-card">
              <div>
                <div className="stat-label">Completed Tasks</div>
                <div className="stat-value" style={{ color: 'var(--success)' }}>
                  {stats.completedCount}
                </div>
              </div>
              <div className="stat-icon" style={{ background: 'var(--success-soft)', color: 'var(--success)' }}>
                <CheckCircle2 size={24} />
              </div>
            </div>

            <div className="card stat-card">
              <div>
                <div className="stat-label">In Progress Tasks</div>
                <div className="stat-value" style={{ color: 'var(--info)' }}>
                  {stats.inProgressCount}
                </div>
              </div>
              <div className="stat-icon" style={{ background: 'var(--info-soft)', color: 'var(--info)' }}>
                <Loader2 size={24} />
              </div>
            </div>

            <div className="card stat-card">
              <div>
                <div className="stat-label">Pending Tasks</div>
                <div className="stat-value" style={{ color: 'var(--warning)' }}>
                  {stats.pendingCount}
                </div>
              </div>
              <div className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}>
                <Clock size={24} />
              </div>
            </div>

            <div className="card stat-card">
              <div>
                <div className="stat-label">Total / Overdue</div>
                <div className="stat-value">
                  {stats.totalTasks}
                  <span style={{ fontSize: '0.95rem', color: 'var(--danger)', marginLeft: 8 }}>
                    ({stats.overdueCount} overdue)
                  </span>
                </div>
              </div>
              <div className="stat-icon" style={{ background: 'var(--primary-soft)', color: 'var(--primary)' }}>
                {stats.overdueCount > 0 ? <AlertTriangle size={24} /> : <ListChecks size={24} />}
              </div>
            </div>
          </div>

          <div className="card">
            <div className="page-header" style={{ marginBottom: 16 }}>
              <h2 style={{ fontSize: '1.1rem' }}>Recent Tasks</h2>
              <Link to="/tasks" className="btn btn-secondary btn-sm">
                View All Tasks
              </Link>
            </div>

            {stats.recentTasks?.length === 0 ? (
              <div className="empty-state">
                <p>No tasks yet. Create your first task to get started.</p>
              </div>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Title</th>
                      <th>Category</th>
                      <th>Status</th>
                      <th>Priority</th>
                      <th>Assignee</th>
                      <th>Due Date</th>
                    </tr>
                  </thead>
                  <tbody>
                    {stats.recentTasks.map((task) => (
                      <tr key={task.id}>
                        <td>
                          <Link to={`/tasks/${task.id}`} style={{ fontWeight: 600, color: 'var(--primary)' }}>
                            {task.title}
                          </Link>
                        </td>
                        <td>{task.category}</td>
                        <td>
                          <StatusBadge status={task.status} />
                        </td>
                        <td>
                          <PriorityBadge priority={task.priority} />
                        </td>
                        <td>{task.assignedToName || 'Unassigned'}</td>
                        <td>{task.dueDate ? new Date(task.dueDate).toLocaleDateString() : '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      )}
    </div>
  );
}
