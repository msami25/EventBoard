import { useEffect, useState } from 'react';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import styles from './AdminDashboard.module.css';

const AdminRsvps = () => {
    const [rsvps, setRsvps] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const axiosPrivate = useAxiosPrivate();

    useEffect(() => {
        const fetchRsvps = async () => {
            try {
                const response = await axiosPrivate.get('/Rsvps');
                setRsvps(response.data);
            } catch {
                console.error('Failed to load RSVPs');
                setError('Could not load RSVPs. Please try again.');
            } finally {
                setLoading(false);
            }
        };

        fetchRsvps();
    }, [axiosPrivate]);

    const getResponseBadge = (response) => {
        switch (response) {
            case 'Yes': return <span className={styles.badgeSuccess}>Yes</span>;
            case 'Maybe': return <span className={styles.badgeWarning}>Maybe</span>;
            case 'No': return <span className={styles.badgeDanger}>No</span>;
            default: return <span className={styles.badgeSecondary}>Unknown</span>;
        }
    };

    if (loading) return <div style={{ padding: '2rem' }}>Loading RSVPs...</div>;

    if (error) return <div className={styles.stateMessage} role="alert">{error}</div>;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>Event RSVPs</h2>
            </div>

            <div className={styles.tableContainer}>
                <table className={styles.customTable}>
                    <thead>
                        <tr>
                            <th>ID</th>
                            <th>Event</th>
                            <th>User</th>
                            <th>Responded</th>
                            <th>Response</th>
                        </tr>
                    </thead>
                    <tbody>
                        {rsvps.map(rsvp => (
                            <tr key={rsvp.id}>
                                <td style={{ color: '#6b7280', fontSize: '0.8rem' }}>{rsvp.id}</td>
                                <td style={{ fontWeight: '500' }}>{rsvp.eventTitle || 'Unknown Event'}</td>
                                <td>{rsvp.userName?.trim() || rsvp.userEmail || 'Unknown User'}</td>
                                <td>{new Date(rsvp.respondedAt).toLocaleDateString()}</td>
                                <td>{getResponseBadge(rsvp.response)}</td>
                            </tr>
                        ))}
                        {rsvps.length === 0 && (
                            <tr>
                                <td colSpan="5" style={{ textAlign: 'center', color: '#6b7280', padding: '3rem' }}>
                                    No RSVPs found.
                                </td>
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>
        </div>
    );
};

export default AdminRsvps;
