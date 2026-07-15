import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

const AdminRoute = () => {
    const { auth, loading } = useAuth();

    if (loading) return null; // Or a nice full-screen loader

    const isAdmin = auth?.roles?.includes('Admin') || auth?.roles === 'Admin';

    return auth?.accessToken && isAdmin ? <Outlet /> : <Navigate to="/login" replace />;
};

export default AdminRoute;
