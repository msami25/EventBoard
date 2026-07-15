import { Outlet, NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { useState } from 'react';
import styles from './AdminLayout.module.css';

const AdminLayout = () => {
    const { logout } = useAuth();
    const navigate = useNavigate();
    const [collapsed, setCollapsed] = useState(false);

    const handleLogout = async () => {
        await logout();
        navigate('/login');
    };

    const toggleSidebar = () => {
        setCollapsed(!collapsed);
    };

    return (
        <div className={styles.layoutWrapper}>
            {/* Sidebar */}
            <aside className={`${styles.sidebar} ${collapsed ? styles.collapsed : ''}`}>
                <div className={styles.sidebarHeader}>
                    {!collapsed && <span className={styles.brand}>EventBoard</span>}
                    <button className={styles.toggleBtn} onClick={toggleSidebar} title="Toggle Sidebar">
                        <i className={`bi ${collapsed ? 'bi-list' : 'bi-chevron-left'}`}></i>
                    </button>
                </div>
                
                <nav className={styles.navMenu}>
                    <NavLink to="/admin" end className={({ isActive }) => `${styles.navItem} ${isActive ? styles.active : ''}`}>
                        <div className={styles.navIcon}><i className="bi bi-grid-1x2"></i></div>
                        <span className={styles.navText}>Dashboard</span>
                    </NavLink>
                    <NavLink to="/admin/events" className={({ isActive }) => `${styles.navItem} ${isActive ? styles.active : ''}`}>
                        <div className={styles.navIcon}><i className="bi bi-calendar-event"></i></div>
                        <span className={styles.navText}>Events</span>
                    </NavLink>
                    <NavLink to="/admin/categories" className={({ isActive }) => `${styles.navItem} ${isActive ? styles.active : ''}`}>
                        <div className={styles.navIcon}><i className="bi bi-tags"></i></div>
                        <span className={styles.navText}>Categories</span>
                    </NavLink>
                    <NavLink to="/admin/bookings" className={({ isActive }) => `${styles.navItem} ${isActive ? styles.active : ''}`}>
                        <div className={styles.navIcon}><i className="bi bi-ticket-perforated"></i></div>
                        <span className={styles.navText}>Bookings</span>
                    </NavLink>
                    <NavLink to="/admin/users" className={({ isActive }) => `${styles.navItem} ${isActive ? styles.active : ''}`}>
                        <div className={styles.navIcon}><i className="bi bi-people"></i></div>
                        <span className={styles.navText}>Users</span>
                    </NavLink>
                </nav>

                <div className={styles.sidebarFooter}>
                    <button onClick={handleLogout} className={styles.navItem} style={{ width: '100%', background: 'transparent', border: 'none', textAlign: 'left' }}>
                        <div className={styles.navIcon}><i className="bi bi-box-arrow-right"></i></div>
                        <span className={styles.navText}>Logout</span>
                    </button>
                </div>
            </aside>

            {/* Main Content */}
            <main className={styles.mainContent}>
                <header className={styles.headerBar}>
                    <h5 style={{ margin: 0, color: '#111827', fontSize: '1rem', fontWeight: '600' }}>Admin Portal</h5>
                </header>
                <div className={styles.contentWrapper}>
                    <Outlet />
                </div>
            </main>
        </div>
    );
};

export default AdminLayout;
