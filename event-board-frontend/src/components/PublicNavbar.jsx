import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import styles from './PublicNavbar.module.css';

const PublicNavbar = () => {
    const { auth, logout } = useAuth();
    const navigate = useNavigate();

    const isAdmin = auth?.roles?.includes('Admin') || auth?.roles === 'Admin';

    const handleLogout = async () => {
        await logout();
        navigate('/');
    };

    return (
        <nav className={styles.navbar}>
            <div className={styles.navContainer}>
                <Link to="/" className={styles.logo}>
                    <span className={styles.logoText}>EventBoard</span>
                </Link>
                <div className={styles.navLinks}>
                    <Link to="/" className={styles.link}>Events</Link>
                    
                    {auth?.user ? (
                        <>
                            <Link to="/events/create" className={styles.link}>Create Event</Link>
                            <Link to="/dashboard" className={styles.link}>My Dashboard</Link>
                            {isAdmin && (
                                <Link to="/admin" className={styles.link}>Admin Panel</Link>
                            )}
                            <button onClick={handleLogout} className={styles.logoutBtn}>Logout</button>
                        </>
                    ) : (
                        <>
                            <Link to="/login" className={styles.link}>Login</Link>
                            <Link to="/register" className={styles.registerBtn}>Register</Link>
                        </>
                    )}
                </div>
            </div>
        </nav>
    );
};

export default PublicNavbar;
