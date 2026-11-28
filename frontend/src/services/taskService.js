import axiosClient from '../api/axiosClient';

export const taskService = {
  async getDashboardStats() {
    const { data } = await axiosClient.get('/tasks/dashboard');
    return data;
  },

  async getTasks(filters = {}) {
    const params = {};
    if (filters.search) params.search = filters.search;
    if (filters.status) params.status = filters.status;
    if (filters.priority) params.priority = filters.priority;
    if (filters.category) params.category = filters.category;
    if (filters.sortBy) params.sortBy = filters.sortBy;
    if (filters.sortDescending !== undefined) params.sortDescending = filters.sortDescending;

    const { data } = await axiosClient.get('/tasks', { params });
    return data;
  },

  async getTaskById(id) {
    const { data } = await axiosClient.get(`/tasks/${id}`);
    return data;
  },

  async createTask(payload) {
    const { data } = await axiosClient.post('/tasks', payload);
    return data;
  },

  async updateTask(id, payload) {
    const { data } = await axiosClient.put(`/tasks/${id}`, payload);
    return data;
  },

  async deleteTask(id) {
    await axiosClient.delete(`/tasks/${id}`);
  },

  async exportCsv() {
    const response = await axiosClient.get('/tasks/export/csv', { responseType: 'blob' });
    return response.data;
  },

  async exportJson() {
    const { data } = await axiosClient.get('/tasks/export/json');
    return data;
  },

  async importTasks(tasks) {
    const { data } = await axiosClient.post('/tasks/import', tasks);
    return data;
  },
};
