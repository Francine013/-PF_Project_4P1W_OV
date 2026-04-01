import { Navigate } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';

export function ProtectedRoute({ children }) {
    const { isAuthenticated, loading } = useAuth();

    if (loading) return <div className="loading-screen"><div className="spinner"></div></div>;
    if (!isAuthenticated) return <Navigate to="/login" replace />;

    return children;
}

export function AdminRoute({ children }) {
    const { isAuthenticated, isAdmin, loading } = useAuth();

    if (loading) return <div className="loading-screen"><div className="spinner"></div></div>;
    if (!isAuthenticated) return <Navigate to="/login" replace />;
    if (!isAdmin) return <Navigate to="/packs" replace />;

    return children;
}
