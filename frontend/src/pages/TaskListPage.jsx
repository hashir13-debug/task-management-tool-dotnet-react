import { useEffect, useState, useCallback, useRef } from 'react';
import { Link } from 'react-router-dom';
import { Plus, Download, Upload, Search, Eye, Pencil, Trash2 } from 'lucide-react';
import { taskService } from '../services/taskService';
import { PriorityBadge, StatusBadge } from '../components/Badges';

export default function TaskListPage() {
  const [tasks, setTasks] = useState([]);
  const [filters, setFilters] = useState({
    search: '',
    status: '',
    priority: '',
    category: '',
  });
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const fileInputRef = useRef(null);

  const loadTasks = useCallback(async () => {
    try {
      setError('');
      const data = await taskService.getTasks(filters);
      setTasks(data);
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to fetch tasks.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadTasks();
    const handler = () => loadTasks();
    window.addEventListener('taskflow:refresh', handler);
    return () => window.removeEventListener('taskflow:refresh', handler);
  }, [loadTasks]);

  const handleDelete = async (id) => {
    if (!window.confirm('Are you sure you want to delete this task?')) return;
    try {
      await taskService.deleteTask(id);
      setMessage('Task deleted successfully.');
      loadTasks();
    } catch (err) {
      setError(err.response?.data?.message || 'Unable to delete task.');
    }
  };

  const handleExportCsv = async () => {
    try {
      const blob = await taskService.exportCsv();
      const url = window.URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `tasks-${new Date().toISOString().slice(0, 10)}.csv`;
      link.click();
      window.URL.revokeObjectURL(url);
    } catch {
      setError('Failed to export CSV.');
    }
  };

  const handleExportJson = async () => {
    try {
      const data = await taskService.exportJson();
      const blob = new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' });
      const url = window.URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `tasks-${new Date().toISOString().slice(0, 10)}.json`;
      link.click();
      window.URL.revokeObjectURL(url);
    } catch {
      setError('Failed to export JSON.');
    }
  };

  const handleImportFile = async (e) => {
    const file = e.target.files?.[0];
    if (!file) return;
    try {
      const text = await file.text();
      const parsed = JSON.parse(text);
      const items = Array.isArray(parsed) ? parsed : [parsed];
      const result = await taskService.importTasks(items);
      setMessage(`Imported ${result.importedCount} task(s), skipped ${result.skippedCount}.`);
      loadTasks();
    } catch {
      setError('Invalid JSON file. Expected an array of task objects with at least a "title" field.');
    } finally {
      e.target.value = '';
    }
  };

  return (
    <div>
      <div className="page-header">
        <div>
          <h1>Task List</h1>
          <p className="page-subtitle">Search, filter, export, import, and manage your tasks</p>
        </div>
        <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
          <button type="button" className="btn btn-secondary btn-sm" onClick={handleExportCsv}>
            <Download size={16} /> Export CSV
          </button>
          <button type="button" className="btn btn-secondary btn-sm" onClick={handleExportJson}>
            <Download size={16} /> Export JSON
          </button>
          <button
            type="button"
            className="btn btn-secondary btn-sm"
            onClick={() => fileInputRef.current?.click()}
          >
            <Upload size={16} /> Import JSON
          </button>
          <input
            ref={fileInputRef}
            type="file"
            accept=".json,application/json"
            style={{ display: 'none' }}
            onChange={handleImportFile}
          />
          <Link to="/tasks/new" className="btn btn-primary btn-sm">
            <Plus size={16} /> Create New Task
          </Link>
        </div>
      </div>

      {message && <div className="alert alert-success">{message}</div>}
      {error && <div className="alert alert-error">{error}</div>}

      <div className="card">
        <div className="filters-bar">
          <div className="search-input" style={{ position: 'relative' }}>
            <Search
              size={16}
              style={{ position: 'absolute', left: 12, top: '50%', transform: 'translateY(-50%)', color: 'var(--text-muted)' }}
            />
            <input
              type="text"
              className="form-control"
              style={{ paddingLeft: 36 }}
              placeholder="Search by title, description, or category..."
              value={filters.search}
              onChange={(e) => setFilters((f) => ({ ...f, search: e.target.value }))}
            />
          </div>

          <select
            className="form-control"
            style={{ width: 160 }}
            value={filters.status}
            onChange={(e) => setFilters((f) => ({ ...f, status: e.target.value }))}
          >
            <option value="">All Statuses</option>
            <option value="Pending">Pending</option>
            <option value="InProgress">In Progress</option>
            <option value="Completed">Completed</option>
          </select>

          <select
            className="form-control"
            style={{ width: 160 }}
            value={filters.priority}
            onChange={(e) => setFilters((f) => ({ ...f, priority: e.target.value }))}
          >
            <option value="">All Priorities</option>
            <option value="Low">Low</option>
            <option value="Medium">Medium</option>
            <option value="High">High</option>
            <option value="Critical">Critical</option>
          </select>

          <input
            type="text"
            className="form-control"
            style={{ width: 160 }}
            placeholder="Category..."
            value={filters.category}
            onChange={(e) => setFilters((f) => ({ ...f, category: e.target.value }))}
          />
        </div>

        {loading ? (
          <div className="empty-state">Loading tasks...</div>
        ) : tasks.length === 0 ? (
          <div className="empty-state">
            <p>No tasks match your current filters.</p>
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
                  <th>Assigned To</th>
                  <th>Due Date</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {tasks.map((task) => (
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
                    <td>
                      <div style={{ display: 'flex', gap: 6 }}>
                        <Link to={`/tasks/${task.id}`} className="btn btn-secondary btn-sm" title="View Details">
                          <Eye size={14} />
                        </Link>
                        <Link to={`/tasks/${task.id}/edit`} className="btn btn-secondary btn-sm" title="Edit Task">
                          <Pencil size={14} />
                        </Link>
                        <button
                          type="button"
                          className="btn btn-danger btn-sm"
                          title="Delete Task"
                          onClick={() => handleDelete(task.id)}
                        >
                          <Trash2 size={14} />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
