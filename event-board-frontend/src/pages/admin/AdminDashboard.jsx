import { useEffect, useState } from 'react';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import styles from './AdminDashboard.module.css';

const AdminDashboard = () => {
    const [stats, setStats] = useState({ users: 0, events: 0, bookings: 0 });
    const [loading, setLoading] = useState(true);
    const axiosPrivate = useAxiosPrivate();

    useEffect(() => {
        const fetchStats = async () => {
            try {
                const [users, events, bookings] = await Promise.all([
                    axiosPrivate.get('/Users'),
                    axiosPrivate.get('/Events'),
                    axiosPrivate.get('/Bookings')
                ]);
                setStats({
                    users: users.data.length,
                    events: events.data.length,
                    bookings: bookings.data.length
                });
            } catch (error) {
                console.error("Error fetching stats", error);
            } finally {
                setLoading(false);
            }
        };
        fetchStats();
    }, [axiosPrivate]);

    if (loading) return <div style={{ padding: '2rem' }}>Loading dashboard...</div>;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>Dashboard Overview</h2>
            </div>
            
            <div className={styles.statsGrid}>
                <div className={styles.glassCard}>
                    <div style={{ display: 'flex', alignItems: 'center', marginBottom: '1rem' }}>
                        <div style={{ background: '#eef2ff', padding: '0.5rem', borderRadius: '8px', marginRight: '0.75rem', border: '1px solid #c7d2fe' }}>
                            <i className="bi bi-people" style={{ fontSize: '1.2rem', color: '#4f46e5' }}></i>
                        </div>
                        <h5 style={{ margin: 0, color: '#4b5563', fontSize: '0.875rem', fontWeight: '500' }}>Total Users</h5>
                    </div>
                    <h2 style={{ margin: 0, color: '#111827', fontSize: '2rem', fontWeight: '700' }}>{stats.users}</h2>
                </div>
                
                <div className={styles.glassCard}>
                    <div style={{ display: 'flex', alignItems: 'center', marginBottom: '1rem' }}>
                        <div style={{ background: '#fdf2f8', padding: '0.5rem', borderRadius: '8px', marginRight: '0.75rem', border: '1px solid #fbcfe8' }}>
                            <i className="bi bi-calendar-event" style={{ fontSize: '1.2rem', color: '#db2777' }}></i>
                        </div>
                        <h5 style={{ margin: 0, color: '#4b5563', fontSize: '0.875rem', fontWeight: '500' }}>Total Events</h5>
                    </div>
                    <h2 style={{ margin: 0, color: '#111827', fontSize: '2rem', fontWeight: '700' }}>{stats.events}</h2>
                </div>

                <div className={styles.glassCard}>
                    <div style={{ display: 'flex', alignItems: 'center', marginBottom: '1rem' }}>
                        <div style={{ background: '#f0fdf4', padding: '0.5rem', borderRadius: '8px', marginRight: '0.75rem', border: '1px solid #bbf7d0' }}>
                            <i className="bi bi-ticket-perforated" style={{ fontSize: '1.2rem', color: '#16a34a' }}></i>
                        </div>
                        <h5 style={{ margin: 0, color: '#4b5563', fontSize: '0.875rem', fontWeight: '500' }}>Total Bookings</h5>
                    </div>
                    <h2 style={{ margin: 0, color: '#111827', fontSize: '2rem', fontWeight: '700' }}>{stats.bookings}</h2>
                </div>
            </div>
            
            <div className={styles.glassCard} style={{ marginTop: '1rem' }}>
                <h4 style={{ marginBottom: '0.5rem', color: '#111827', fontWeight: '600', fontSize: '1.1rem' }}>Welcome to the Control Panel</h4>
                <p style={{ color: '#4b5563', lineHeight: '1.5', fontSize: '0.9rem', margin: 0 }}>
                    Use the sidebar to navigate through the admin features. You can manage users, approve event bookings, 
                    create new events, upload cover images, and manage event categories.
                </p>
            </div>
        </div>
    );
};
export default AdminDashboard;
