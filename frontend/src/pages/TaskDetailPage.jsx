import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Calendar, Folder, Pencil, Trash2, User } from 'lucide-react';
import { taskService } from '../services/taskService';
import { PriorityBadge, StatusBadge } from '../components/Badges';

export default function TaskDetailPage() {
  const { id } = useParams();
  const navigate = useNavigate();
  const [task, setTask] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    taskService
      .getTaskById(id)
      .then((data) => {
        if (active) setTask(data);
      })
      .catch((err) => {
        if (active) setError(err.response?.data?.message || 'Task not found.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [id]);

  const handleDelete = async () => {
    if (!window.confirm('Delete this task permanently?')) return;
    try {
      await taskService.deleteTask(id);
      navigate('/tasks');
    } catch (err) {
      setError(err.response?.data?.message || 'Unable to delete task.');
    }
  };

  if (loading) return <div className="card">Loading task details...</div>;

  if (error || !task) {
    return (
      <div className="card">
        <div className="alert alert-error">{error || 'Task not found.'}</div>
        <Link to="/tasks" className="btn btn-secondary">
          <ArrowLeft size={16} /> Back to Task List
        </Link>
      </div>
    );
  }

  return (
    <div>
      <div className="page-header">
        <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
          <Link to="/tasks" className="btn btn-secondary btn-sm">
            <ArrowLeft size={16} /> Back
          </Link>
          <div>
            <h1>{task.title}</h1>
            <p className="page-subtitle">Task #{task.id}</p>
          </div>
        </div>
        <div style={{ display: 'flex', gap: 10 }}>
          <Link to={`/tasks/${task.id}/edit`} className="btn btn-primary btn-sm">
            <Pencil size={16} /> Edit Task
          </Link>
          <button type="button" className="btn btn-danger btn-sm" onClick={handleDelete}>
            <Trash2 size={16} /> Delete
          </button>
        </div>
      </div>

      <div className="card">
        <div style={{ display: 'flex', gap: 12, marginBottom: 20, flexWrap: 'wrap' }}>
          <StatusBadge status={task.status} />
          <PriorityBadge priority={task.priority} />
          <span className="badge badge-low">
            <Folder size={13} /> {task.category}
          </span>
        </div>

        <h3 style={{ fontSize: '0.95rem', marginBottom: 8, color: 'var(--text-muted)' }}>Description</h3>
        <p style={{ marginBottom: 24, whiteSpace: 'pre-wrap' }}>
          {task.description || 'No description provided for this task.'}
        </p>

        <div className="form-grid" style={{ paddingTop: 20, borderTop: '1px solid var(--border)' }}>
          <div>
            <small className="stat-label" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <User size={14} /> Assigned To
            </small>
            <div style={{ fontWeight: 600, marginTop: 4 }}>{task.assignedToName || 'Unassigned'}</div>
          </div>
          <div>
            <small className="stat-label" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <User size={14} /> Created By
            </small>
            <div style={{ fontWeight: 600, marginTop: 4 }}>{task.createdByName}</div>
          </div>
          <div>
            <small className="stat-label" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <Calendar size={14} /> Due Date
            </small>
            <div style={{ fontWeight: 600, marginTop: 4 }}>
              {task.dueDate ? new Date(task.dueDate).toLocaleDateString() : 'No due date'}
            </div>
          </div>
          <div>
            <small className="stat-label" style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <Calendar size={14} /> Created At
            </small>
            <div style={{ fontWeight: 600, marginTop: 4 }}>
              {new Date(task.createdAt).toLocaleString()}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
