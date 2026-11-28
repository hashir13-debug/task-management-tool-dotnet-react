import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Save } from 'lucide-react';
import { taskService } from '../services/taskService';
import { authService } from '../services/authService';

export default function TaskFormPage() {
  const { id } = useParams();
  const isEdit = Boolean(id);
  const navigate = useNavigate();

  const [users, setUsers] = useState([]);
  const [form, setForm] = useState({
    title: '',
    description: '',
    status: 'Pending',
    priority: 'Medium',
    category: 'General',
    dueDate: '',
    assignedToId: '',
  });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    authService.getUsers().then(setUsers).catch(() => {});

    if (isEdit) {
      taskService
        .getTaskById(id)
        .then((task) => {
          setForm({
            title: task.title || '',
            description: task.description || '',
            status: task.status || 'Pending',
            priority: task.priority || 'Medium',
            category: task.category || 'General',
            dueDate: task.dueDate ? task.dueDate.slice(0, 10) : '',
            assignedToId: task.assignedToId ? String(task.assignedToId) : '',
          });
        })
        .catch((err) => setError(err.response?.data?.message || 'Unable to load task.'));
    }
  }, [id, isEdit]);

  const handleChange = (e) => {
    setForm((prev) => ({ ...prev, [e.target.name]: e.target.value }));
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    const payload = {
      title: form.title,
      description: form.description,
      status: form.status,
      priority: form.priority,
      category: form.category || 'General',
      dueDate: form.dueDate ? new Date(form.dueDate).toISOString() : null,
      assignedToId: form.assignedToId ? Number(form.assignedToId) : null,
    };

    try {
      if (isEdit) {
        await taskService.updateTask(id, payload);
        navigate(`/tasks/${id}`);
      } else {
        const created = await taskService.createTask(payload);
        navigate(`/tasks/${created.id}`);
      }
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to save task.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div>
      <div className="page-header">
        <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
          <Link to="/tasks" className="btn btn-secondary btn-sm">
            <ArrowLeft size={16} /> Back
          </Link>
          <div>
            <h1>{isEdit ? 'Edit Task' : 'Create New Task'}</h1>
            <p className="page-subtitle">
              {isEdit ? 'Update task details, status, priority, or assignee' : 'Add a new task to the workspace'}
            </p>
          </div>
        </div>
      </div>

      <div className="card" style={{ maxWidth: 780 }}>
        {error && <div className="alert alert-error">{error}</div>}

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label htmlFor="title">Task Title *</label>
            <input
              id="title"
              name="title"
              type="text"
              className="form-control"
              placeholder="e.g., Implement SignalR real-time task notifications"
              value={form.title}
              onChange={handleChange}
              required
              minLength={2}
            />
          </div>

          <div className="form-group">
            <label htmlFor="description">Description</label>
            <textarea
              id="description"
              name="description"
              rows={4}
              className="form-control"
              placeholder="Provide acceptance criteria or implementation notes..."
              value={form.description}
              onChange={handleChange}
            />
          </div>

          <div className="form-grid">
            <div className="form-group">
              <label htmlFor="status">Status</label>
              <select id="status" name="status" className="form-control" value={form.status} onChange={handleChange}>
                <option value="Pending">Pending</option>
                <option value="InProgress">In Progress</option>
                <option value="Completed">Completed</option>
              </select>
            </div>

            <div className="form-group">
              <label htmlFor="priority">Priority</label>
              <select
                id="priority"
                name="priority"
                className="form-control"
                value={form.priority}
                onChange={handleChange}
              >
                <option value="Low">Low</option>
                <option value="Medium">Medium</option>
                <option value="High">High</option>
                <option value="Critical">Critical</option>
              </select>
            </div>

            <div className="form-group">
              <label htmlFor="category">Category</label>
              <input
                id="category"
                name="category"
                type="text"
                className="form-control"
                placeholder="Backend, Frontend, DevOps..."
                value={form.category}
                onChange={handleChange}
              />
            </div>

            <div className="form-group">
              <label htmlFor="dueDate">Due Date</label>
              <input
                id="dueDate"
                name="dueDate"
                type="date"
                className="form-control"
                value={form.dueDate}
                onChange={handleChange}
              />
            </div>

            <div className="form-group">
              <label htmlFor="assignedToId">Assign To User</label>
              <select
                id="assignedToId"
                name="assignedToId"
                className="form-control"
                value={form.assignedToId}
                onChange={handleChange}
              >
                <option value="">Assign to myself</option>
                {users.map((u) => (
                  <option key={u.id} value={u.id}>
                    {u.fullName} ({u.role})
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div style={{ display: 'flex', gap: 12, marginTop: 12 }}>
            <button type="submit" className="btn btn-primary" disabled={loading}>
              <Save size={16} />
              <span>{loading ? 'Saving...' : isEdit ? 'Update Task' : 'Create Task'}</span>
            </button>
            <Link to="/tasks" className="btn btn-secondary">
              Cancel
            </Link>
          </div>
        </form>
      </div>
    </div>
  );
}
