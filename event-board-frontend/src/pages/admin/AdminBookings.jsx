import { useEffect, useState } from 'react';
import { toast } from 'react-hot-toast';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import styles from './AdminDashboard.module.css';

const AdminBookings = () => {
    const [bookings, setBookings] = useState([]);
    const [loading, setLoading] = useState(true);
    const axiosPrivate = useAxiosPrivate();

    useEffect(() => {
        fetchBookings();
    }, [axiosPrivate]);

    const fetchBookings = async () => {
        try {
            const res = await axiosPrivate.get('/Bookings');
            setBookings(res.data);
        } catch (err) {
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    const handleStatusChange = async (id, newStatus) => {
        try {
            await axiosPrivate.put(`/Bookings/${id}/status`, parseInt(newStatus), {
                headers: { 'Content-Type': 'application/json' }
            });
            fetchBookings();
            toast.success('Status updated');
        } catch (err) {
            toast.error('Failed to update status');
        }
    };

    const getStatusBadge = (status) => {
        switch(status) {
            case 0: return <span className={styles.badgeWarning}>Pending</span>;
            case 1: return <span className={styles.badgeSuccess}>Approved</span>;
            case 2: return <span className={styles.badgeDanger}>Rejected</span>;
            default: return <span className={styles.badgeSecondary}>Unknown</span>;
        }
    };

    if (loading) return <div style={{ padding: '2rem' }}>Loading bookings...</div>;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>Manage Bookings</h2>
            </div>
            
            <div className={styles.tableContainer}>
                <table className={styles.customTable}>
                    <thead>
                        <tr>
                            <th>ID</th>
                            <th>Event</th>
                            <th>User</th>
                            <th>Date Booked</th>
                            <th>Status</th>
                            <th>Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        {bookings.map(b => (
                            <tr key={b.id}>
                                <td style={{ color: '#6b7280', fontSize: '0.8rem' }}>{b.id}</td>
                                <td style={{ fontWeight: '500' }}>{b.event?.title || 'Unknown Event'}</td>
                                <td>{b.user?.userName || 'Unknown User'}</td>
                                <td>{new Date(b.bookingDate).toLocaleDateString()}</td>
                                <td>{getStatusBadge(b.status)}</td>
                                <td>
                                    <select 
                                        className="form-select form-select-sm" 
                                        value={b.status} 
                                        onChange={(e) => handleStatusChange(b.id, e.target.value)}
                                        style={{ width: '130px', borderRadius: '4px', fontSize: '0.8rem' }}
                                    >
                                        <option value="0">Pending</option>
                                        <option value="1">Approve</option>
                                        <option value="2">Reject</option>
                                    </select>
                                </td>
                            </tr>
                        ))}
                        {bookings.length === 0 && (
                            <tr><td colSpan="6" style={{ textAlign: 'center', color: '#6b7280', padding: '3rem' }}>No bookings found.</td></tr>
                        )}
                    </tbody>
                </table>
            </div>
        </div>
    );
};
export default AdminBookings;
