import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'react-hot-toast';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import { axiosPublic } from '../../services/api';
import ImageUpload from '../../components/ImageUpload';
import ConfirmDialog from '../../components/ConfirmDialog';
import styles from './AdminDashboard.module.css';

const AdminEvents = () => {
    const [events, setEvents] = useState([]);
    const [loading, setLoading] = useState(true);
    const [deleteDialog, setDeleteDialog] = useState({ isOpen: false, eventId: null });
    const axiosPrivate = useAxiosPrivate();

    const fetchEvents = useCallback(async () => {
        try {
            const response = await axiosPublic.get('/Events');
            setEvents(response.data);
        } catch {
            console.error('Failed to load events');
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        let active = true;

        axiosPublic.get('/Events')
            .then((response) => {
                if (active) setEvents(response.data);
            })
            .catch(() => console.error('Failed to reload events'))
            .finally(() => {
                if (active) setLoading(false);
            });

        return () => {
            active = false;
        };
    }, []);

    const confirmDelete = async () => {
        if (!deleteDialog.eventId) return;

        try {
            await axiosPrivate.delete(`/Events/${deleteDialog.eventId}`);
            await fetchEvents();
            toast.success('Event deleted successfully');
        } catch {
            toast.error('Failed to delete event');
        } finally {
            setDeleteDialog({ isOpen: false, eventId: null });
        }
    };

    if (loading) return <div style={{ padding: '2rem' }}>Loading events...</div>;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>Manage Events</h2>
                <Link to="/events/create" className={styles.btnGradient}>
                    + Create Event
                </Link>
            </div>

            <div className={styles.tableContainer}>
                <table className={styles.customTable}>
                    <thead>
                        <tr>
                            <th>Title</th>
                            <th>Date</th>
                            <th>Location</th>
                            <th>Category</th>
                            <th>Image</th>
                            <th>Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        {events.map((event) => (
                            <tr key={event.id}>
                                <td style={{ fontWeight: '500' }}>{event.title}</td>
                                <td>{new Date(event.date).toLocaleDateString()}</td>
                                <td><i className="bi bi-geo-alt me-1 text-muted"></i>{event.location}</td>
                                <td><span className={styles.badgePrimary}>{event.category?.name}</span></td>
                                <td style={{ minWidth: '220px' }}>
                                    <ImageUpload
                                        eventId={event.id}
                                        currentImage={event.imagePath}
                                        onUploadSuccess={fetchEvents}
                                    />
                                </td>
                                <td>
                                    <button
                                        type="button"
                                        className="btn btn-sm btn-outline-danger"
                                        style={{ borderRadius: '4px', fontSize: '0.75rem', padding: '0.2rem 0.5rem' }}
                                        onClick={() => setDeleteDialog({ isOpen: true, eventId: event.id })}
                                    >
                                        Delete
                                    </button>
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>

            <ConfirmDialog
                isOpen={deleteDialog.isOpen}
                title="Delete Event"
                message="Are you sure you want to delete this event? This action cannot be undone."
                onConfirm={confirmDelete}
                onCancel={() => setDeleteDialog({ isOpen: false, eventId: null })}
            />
        </div>
    );
};

export default AdminEvents;
