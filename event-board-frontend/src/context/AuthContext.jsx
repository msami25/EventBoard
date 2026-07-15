import { createContext, useContext, useState, useEffect } from 'react';
import { jwtDecode } from 'jwt-decode';
import { axiosPublic } from '../services/api';

const AuthContext = createContext();

export const AuthProvider = ({ children }) => {
    const [auth, setAuth] = useState(null);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        // Initially, try to see if we have an access token in localStorage
        // Note: For better security, keep access token in memory only,
        // but localStorage survives hard reloads. 
        const storedToken = localStorage.getItem('accessToken');
        if (storedToken) {
            try {
                const decoded = jwtDecode(storedToken);
                setAuth({
                    accessToken: storedToken,
                    user: decoded,
                    roles: decoded.role || decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
                });
            } catch (err) {
                console.error("Invalid token in storage");
                localStorage.removeItem('accessToken');
            }
        }
        setLoading(false);
    }, []);

    const login = async (email, password) => {
        const response = await axiosPublic.post('/Auth/login', { email, password });
        if (response.data.success) {
            const accessToken = response.data.accessToken;
            localStorage.setItem('accessToken', accessToken);
            const decoded = jwtDecode(accessToken);
            setAuth({
                accessToken,
                user: decoded,
                roles: decoded.role || decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
            });
        }
        return response.data;
    };

    const logout = async () => {
        try {
            await axiosPublic.post('/Auth/logout', {}, {
                headers: { 'Authorization': `Bearer ${auth?.accessToken}` }
            });
        } catch (err) {
            console.error("Logout failed", err);
        } finally {
            setAuth(null);
            localStorage.removeItem('accessToken');
        }
    };

    const refresh = async () => {
        try {
            const response = await axiosPublic.post('/Auth/refresh', {}, {
                withCredentials: true // Important to send the HttpOnly cookie
            });
            if (response.data.success) {
                const accessToken = response.data.accessToken;
                localStorage.setItem('accessToken', accessToken);
                const decoded = jwtDecode(accessToken);
                setAuth({
                    accessToken,
                    user: decoded,
                    roles: decoded.role || decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
                });
                return accessToken;
            }
        } catch (err) {
            console.error("Refresh token failed", err);
            setAuth(null);
            localStorage.removeItem('accessToken');
            throw err;
        }
    };

    return (
        <AuthContext.Provider value={{ auth, setAuth, login, logout, refresh, loading }}>
            {children}
        </AuthContext.Provider>
    );
};

export const useAuth = () => useContext(AuthContext);
