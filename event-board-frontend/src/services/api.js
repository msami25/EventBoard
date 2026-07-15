import axios from 'axios';

const BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5100/api';
export const BACKEND_URL = BASE_URL.replace('/api', '');

// NOTE: Do NOT set a default Content-Type header here.
// Axios auto-detects: application/json for objects, multipart/form-data for FormData.
// Setting a default overrides this and breaks file uploads (causes 415).

export const axiosPublic = axios.create({
    baseURL: BASE_URL
});

export const axiosPrivate = axios.create({
    baseURL: BASE_URL,
    withCredentials: true
});
