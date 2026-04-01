import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';

export default function Navbar() {
    const { user, isAdmin, isAuthenticated, logout } = useAuth();
    const navigate = useNavigate();

    const handleLogout = () => {
        logout();
        navigate('/login');
    };

    return (
        <nav className="navbar">
            <div className="navbar-inner">
                <Link to="/" className="navbar-brand">
                    <span className="brand-text">4Pics1Word</span>
                </Link>

                <div className="navbar-links">
                    {isAuthenticated ? (
                        <>
                            <Link to="/packs" className="nav-link">
                                Packs
                            </Link>
                            <Link to="/profile" className="nav-link">
                                Profile
                            </Link>
                            {isAdmin && (
                                <div className="nav-dropdown">
                                    <span className="nav-link nav-dropdown-trigger">
                                        Admin
                                        <span className="dropdown-arrow">▾</span>
                                    </span>
                                    <div className="nav-dropdown-menu">
                                        <Link to="/admin/images" className="dropdown-item">Images</Link>
                                        <Link to="/admin/tags" className="dropdown-item">Tags</Link>
                                        <Link to="/admin/puzzles" className="dropdown-item">Puzzles</Link>
                                        <Link to="/admin/packs" className="dropdown-item">Packs</Link>
                                    </div>
                                </div>
                            )}
                            <div className="nav-user">
                                <span className="user-email">{user?.email}</span>
                                {isAdmin && <span className="admin-badge">ADMIN</span>}
                                <button onClick={handleLogout} className="btn btn-outline btn-sm">Logout</button>
                            </div>
                        </>
                    ) : (
                        <>
                            {/* <Link to="/login" className="nav-link">Login</Link> */}
                            {/* <Link to="/register" className="btn btn-primary btn-sm">Register</Link> */}
                        </>
                    )}
                </div>
            </div>
        </nav>
    );
}
