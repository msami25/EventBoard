import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

const ProtectedRoute = () => {
    const { auth, loading } = useAuth();
    const location = useLocation();

    if (loading) {
        return (
            <div className="container py-5 text-center">
                <div className="spinner-border" role="status" aria-label="Loading authentication"></div>
            </div>
        );
    }

    return auth?.accessToken
        ? <Outlet />
        : <Navigate to="/login" state={{ from: location }} replace />;
};

export default ProtectedRoute;
