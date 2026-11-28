import axiosClient from '../api/axiosClient';

export const authService = {
  async register(payload) {
    const { data } = await axiosClient.post('/auth/register', payload);
    return data;
  },

  async login(payload) {
    const { data } = await axiosClient.post('/auth/login', payload);
    return data;
  },

  async getProfile() {
    const { data } = await axiosClient.get('/auth/profile');
    return data;
  },

  async getUsers() {
    const { data } = await axiosClient.get('/auth/users');
    return data;
  },
};
