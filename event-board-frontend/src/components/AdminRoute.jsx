import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

const AdminRoute = () => {
    const { auth, loading } = useAuth();
    const location = useLocation();

    if (loading) return null; // Or a nice full-screen loader

    const isAdmin = auth?.roles?.includes('Admin') || auth?.roles === 'Admin';

    if (!auth?.accessToken) {
        return <Navigate to="/login" state={{ from: location }} replace />;
    }

    return isAdmin ? <Outlet /> : <Navigate to="/dashboard" replace />;
};

export default AdminRoute;
