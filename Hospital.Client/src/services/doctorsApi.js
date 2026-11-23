import { http } from './http.js';

const root = '/Doctors';

export const doctorsApi = {
  async list(signal) { return (await http.get(root, { signal })).data; },
  async get(id, signal) { return (await http.get(`${root}/${id}`, { signal })).data; },
  async create(payload) { return (await http.post(root, payload)).data; },
  async update(id, payload) { return (await http.put(`${root}/${id}`, payload)).data; },
  async remove(id) { return http.delete(`${root}/${id}`); },
  async adultDoctors(signal) { return (await http.get(`${root}/GetAdultDoctors`, { signal })).data; },
  async search(name, signal) { return (await http.get(`${root}/search`, { params: { name }, signal })).data; },
  async withPatients(signal) { return (await http.get(`${root}/with-patients`, { signal })).data; },
  async page(pageNumber, pageSize, signal) {
    return (await http.get(`${root}/pagination`, { params: { pageNumber, pageSize }, signal })).data;
  },
  async sorted(signal) { return (await http.get(`${root}/sorted`, { signal })).data; },
};
