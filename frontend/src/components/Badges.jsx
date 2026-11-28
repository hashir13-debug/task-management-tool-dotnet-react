export function StatusBadge({ status }) {
  const normalized = (status || 'Pending').toLowerCase();
  const label = status === 'InProgress' ? 'In Progress' : status || 'Pending';
  return <span className={`badge badge-${normalized}`}>{label}</span>;
}

export function PriorityBadge({ priority }) {
  const normalized = (priority || 'Medium').toLowerCase();
  return <span className={`badge badge-${normalized}`}>{priority || 'Medium'}</span>;
}
