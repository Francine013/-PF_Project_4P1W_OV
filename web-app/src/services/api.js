import axios from 'axios';

export const AUTH_API = 'http://localhost:5000';
export const RESOURCE_API = 'http://localhost:5001';

const authApi = axios.create({ baseURL: AUTH_API });
const resourceApi = axios.create({ baseURL: RESOURCE_API });

// JWT interceptor
const addAuthHeader = (config) => {
  const token = localStorage.getItem('token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
};

authApi.interceptors.request.use(addAuthHeader);
resourceApi.interceptors.request.use(addAuthHeader);

// Auth endpoints
export const login = (email, password) =>
  authApi.post('/auth/login', { email, password });

export const register = (email, password) =>
  authApi.post('/auth/register', { email, password });

export const getMe = () => authApi.get('/auth/me');

// Player endpoints
export const getPacks = (random = true) =>
  resourceApi.get(`/packs?random=${random}`);

export const getPack = (id) =>
  resourceApi.get(`/packs/${id}`);

export const getNextPuzzle = (packId) =>
  resourceApi.get(`/puzzles/next?packId=${packId}`);

export const submitGuess = (puzzleId, guess) =>
  resourceApi.post('/game/submit', { puzzleId, guess });

export const getProgress = () =>
  resourceApi.get('/profile/progress');

export const restartPack = (packId) =>
  resourceApi.post('/game/restart', null, { params: { packId } });

// CMS: Images
export const getImages = (tag) =>
  resourceApi.get(`/cms/images${tag ? `?tag=${tag}` : ''}`);

export const uploadImage = (formData) =>
  resourceApi.post('/cms/images', formData, {
    headers: { 'Content-Type': 'multipart/form-data' }
  });

export const deleteImage = (id) =>
  resourceApi.delete(`/cms/images/${id}`);

export const addImageTag = (imageId, tagName) =>
  resourceApi.post(`/cms/images/${imageId}/tags`, { name: tagName });

export const removeImageTag = (imageId, tagName) =>
  resourceApi.delete(`/cms/images/${imageId}/tags/${tagName}`);

// CMS: Tags
export const getTags = () => resourceApi.get('/cms/tags');
export const createTag = (name) => resourceApi.post('/cms/tags', { name });
export const deleteTag = (id) => resourceApi.delete(`/cms/tags/${id}`);

// CMS: Puzzles
export const getPuzzles = (packId) =>
  resourceApi.get(`/cms/puzzles${packId ? `?packId=${packId}` : ''}`);

export const createPuzzle = (data) =>
  resourceApi.post('/cms/puzzles', data);

export const updatePuzzle = (id, data) =>
  resourceApi.put(`/cms/puzzles/${id}`, data);

export const deletePuzzle = (id) =>
  resourceApi.delete(`/cms/puzzles/${id}`);

// CMS: Packs
export const getCmsPacks = () => resourceApi.get('/cms/packs');

export const createPack = (data) =>
  resourceApi.post('/cms/packs', data);

export const updatePack = (id, data) =>
  resourceApi.put(`/cms/packs/${id}`, data);

export const deletePack = (id) =>
  resourceApi.delete(`/cms/packs/${id}`);

export const togglePublish = (id) =>
  resourceApi.post(`/cms/packs/${id}/publish`);
