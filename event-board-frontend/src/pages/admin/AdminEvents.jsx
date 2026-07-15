import { useEffect, useState } from 'react';
import { toast } from 'react-hot-toast';
import { jwtDecode } from 'jwt-decode';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import { axiosPublic } from '../../services/api';
import ImageUpload from '../../components/ImageUpload';
import ConfirmDialog from '../../components/ConfirmDialog';
import styles from './AdminDashboard.module.css';

const AdminEvents = () => {
    const [events, setEvents] = useState([]);
    const [categories, setCategories] = useState([]);
    const [loading, setLoading] = useState(true);
    const [showForm, setShowForm] = useState(false);
    const [deleteDialog, setDeleteDialog] = useState({ isOpen: false, eventId: null });
    
    // Form state
    const [formData, setFormData] = useState({
        title: '',
        description: '',
        date: '',
        location: '',
        categoryId: ''
    });

    const axiosPrivate = useAxiosPrivate();

    useEffect(() => {
        fetchEvents();
        fetchCategories();
    }, [axiosPrivate]);

    const fetchEvents = async () => {
        try {
            const res = await axiosPublic.get('/Events');
            setEvents(res.data);
        } catch (err) {
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    const fetchCategories = async () => {
        try {
            const res = await axiosPublic.get('/Categories');
            setCategories(res.data);
        } catch (err) {
            console.error(err);
        }
    };

    const handleDelete = (id) => {
        setDeleteDialog({ isOpen: true, eventId: id });
    };

    const confirmDelete = async () => {
        if (!deleteDialog.eventId) return;
        try {
            await axiosPrivate.delete(`/Events/${deleteDialog.eventId}`);
            fetchEvents();
            toast.success('Event deleted successfully');
            setDeleteDialog({ isOpen: false, eventId: null });
        } catch (err) {
            toast.error('Failed to delete event');
            setDeleteDialog({ isOpen: false, eventId: null });
        }
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        try {
            const token = localStorage.getItem('accessToken');
            if(!token) throw new Error("No token");
            const payload = jwtDecode(token);
            const userId = payload.sub || payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];

            // Normalize datetime-local value (e.g. "2026-07-15T18:30" → "2026-07-15T18:30:00")
            let dateValue = formData.date;
            if (dateValue && !dateValue.match(/\d{2}:\d{2}:\d{2}/)) {
                dateValue += ':00';
            }

            const eventPayload = {
                title: formData.title,
                description: formData.description,
                date: dateValue,
                location: formData.location,
                categoryId: parseInt(formData.categoryId),
                organizerId: userId
            };

            await axiosPrivate.post('/Events', eventPayload);
            setShowForm(false);
            setFormData({ title: '', description: '', date: '', location: '', categoryId: '' });
            fetchEvents();
            toast.success('Event created successfully');
        } catch (err) {
            console.error(err);
            toast.error('Failed to create event');
        }
    };

    if (loading) return <div style={{ padding: '2rem' }}>Loading events...</div>;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>Manage Events</h2>
                <button 
                    className={styles.btnGradient}
                    onClick={() => setShowForm(!showForm)}
                >
                    {showForm ? 'Cancel' : '+ Create Event'}
                </button>
            </div>

            {showForm && (
                <div className={styles.glassCard} style={{ marginBottom: '2rem' }}>
                    <h4 style={{ marginBottom: '1.5rem', color: '#111827', fontSize: '1.1rem', fontWeight: '600' }}>Create New Event</h4>
                    <form onSubmit={handleSubmit} style={{ display: 'grid', gap: '1rem' }}>
                        <div>
                            <label className="form-label" style={{ fontWeight: '500', color: '#4b5563', fontSize: '0.85rem' }}>Title</label>
                            <input type="text" className="form-control form-control-sm" required 
                                value={formData.title} onChange={e => setFormData({...formData, title: e.target.value})} 
                                style={{ borderRadius: '6px' }} />
                        </div>
                        <div>
                            <label className="form-label" style={{ fontWeight: '500', color: '#4b5563', fontSize: '0.85rem' }}>Description</label>
                            <textarea className="form-control form-control-sm" rows="3" required
                                value={formData.description} onChange={e => setFormData({...formData, description: e.target.value})}
                                style={{ borderRadius: '6px' }}></textarea>
                        </div>
                        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '1rem' }}>
                            <div>
                                <label className="form-label" style={{ fontWeight: '500', color: '#4b5563', fontSize: '0.85rem' }}>Date & Time</label>
                                <input type="datetime-local" className="form-control form-control-sm" required
                                    value={formData.date} onChange={e => setFormData({...formData, date: e.target.value})} 
                                    style={{ borderRadius: '6px' }}/>
                            </div>
                            <div>
                                <label className="form-label" style={{ fontWeight: '500', color: '#4b5563', fontSize: '0.85rem' }}>Category</label>
                                <select className="form-select form-select-sm" required
                                    value={formData.categoryId} onChange={e => setFormData({...formData, categoryId: e.target.value})}
                                    style={{ borderRadius: '6px' }}>
                                    <option value="">Select a category</option>
                                    {categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
                                </select>
                            </div>
                        </div>
                        <div>
                            <label className="form-label" style={{ fontWeight: '500', color: '#4b5563', fontSize: '0.85rem' }}>Location</label>
                            <input type="text" className="form-control form-control-sm" placeholder="e.g. London, New York" required
                                value={formData.location} onChange={e => setFormData({...formData, location: e.target.value})} 
                                style={{ borderRadius: '6px' }}/>
                        </div>
                        <button type="submit" className={styles.btnGradient} style={{ justifySelf: 'start', marginTop: '0.5rem' }}>Submit Event</button>
                    </form>
                </div>
            )}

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
                        {events.map(event => (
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
                                    <button className="btn btn-sm btn-outline-danger" style={{ borderRadius: '4px', fontSize: '0.75rem', padding: '0.2rem 0.5rem' }} onClick={() => handleDelete(event.id)}>Delete</button>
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
