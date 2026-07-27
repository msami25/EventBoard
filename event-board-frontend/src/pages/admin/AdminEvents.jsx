import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'react-hot-toast';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import { axiosPublic } from '../../services/api';
import ImageUpload from '../../components/ImageUpload';
import ConfirmDialog from '../../components/ConfirmDialog';
import styles from './AdminDashboard.module.css';

const emptyEditForm = {
    title: '',
    description: '',
    date: '',
    location: '',
    categoryId: ''
};

const toLocalDateTimeInput = (value) => {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '';

    const localDate = new Date(date.getTime() - date.getTimezoneOffset() * 60_000);
    return localDate.toISOString().slice(0, 16);
};

const getUpdateError = (error) => {
    const status = error?.response?.status;
    if (status === 400) return 'Review the event details and try again.';
    if (status === 401 || status === 403) return 'You are not authorized to update this event.';
    if (status === 404) return 'This event no longer exists. Refresh the page and try again.';
    return 'The event could not be updated. Please try again.';
};

const AdminEvents = () => {
    const [events, setEvents] = useState([]);
    const [categories, setCategories] = useState([]);
    const [categoriesLoading, setCategoriesLoading] = useState(true);
    const [loading, setLoading] = useState(true);
    const [deleteDialog, setDeleteDialog] = useState({ isOpen: false, eventId: null });
    const [editingEvent, setEditingEvent] = useState(null);
    const [editForm, setEditForm] = useState(emptyEditForm);
    const [editError, setEditError] = useState('');
    const [saving, setSaving] = useState(false);
    const titleInputRef = useRef(null);
    const axiosPrivate = useAxiosPrivate();

    const fetchEvents = useCallback(async () => {
        try {
            const response = await axiosPublic.get('/Events');
            setEvents(response.data);
        } catch {
            toast.error('Events could not be loaded. Please refresh the page.');
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        let active = true;

        Promise.all([
            axiosPublic.get('/Events'),
            axiosPublic.get('/Categories')
        ])
            .then(([eventsResponse, categoriesResponse]) => {
                if (!active) return;
                setEvents(Array.isArray(eventsResponse.data) ? eventsResponse.data : []);
                setCategories(
                    Array.isArray(categoriesResponse.data) ? categoriesResponse.data : []
                );
            })
            .catch(() => {
                if (active) {
                    toast.error('Events and categories could not be loaded. Please refresh the page.');
                }
            })
            .finally(() => {
                if (active) {
                    setLoading(false);
                    setCategoriesLoading(false);
                }
            });

        return () => {
            active = false;
        };
    }, []);

    useEffect(() => {
        if (!editingEvent) return undefined;

        titleInputRef.current?.focus();
        const closeOnEscape = (event) => {
            if (event.key === 'Escape' && !saving) {
                setEditingEvent(null);
                setEditError('');
            }
        };

        document.addEventListener('keydown', closeOnEscape);
        return () => document.removeEventListener('keydown', closeOnEscape);
    }, [editingEvent, saving]);

    const openEditor = (event) => {
        setEditingEvent(event);
        setEditForm({
            title: event.title ?? '',
            description: event.description ?? '',
            date: toLocalDateTimeInput(event.date),
            location: event.location ?? '',
            categoryId: String(event.categoryId ?? '')
        });
        setEditError('');
    };

    const closeEditor = () => {
        if (saving) return;
        setEditingEvent(null);
        setEditError('');
    };

    const updateEditField = (event) => {
        const { name, value } = event.target;
        setEditForm((current) => ({ ...current, [name]: value }));
    };

    const submitEdit = async (event) => {
        event.preventDefault();
        if (!editingEvent || saving) return;

        const title = editForm.title.trim();
        const description = editForm.description.trim();
        const location = editForm.location.trim();
        const date = new Date(editForm.date);
        const categoryId = Number(editForm.categoryId);

        if (!title || !editForm.date || !editForm.categoryId) {
            setEditError('Title, date and time, and category are required.');
            return;
        }
        if (Number.isNaN(date.getTime())) {
            setEditError('Choose a valid date and time.');
            return;
        }
        if (!Number.isInteger(categoryId) || categoryId <= 0) {
            setEditError('Choose a valid category.');
            return;
        }

        const payload = {
            id: editingEvent.id,
            title,
            description,
            date: date.toISOString(),
            location,
            imagePath: editingEvent.imagePath,
            categoryId,
            organizerId: editingEvent.organizerId
        };

        setSaving(true);
        setEditError('');
        try {
            await axiosPrivate.put(`/Events/${editingEvent.id}`, payload);
            const selectedCategory = categories.find(
                (category) => category.id === categoryId
            );
            setEvents((current) => current.map((currentEvent) => (
                currentEvent.id === editingEvent.id
                    ? {
                        ...currentEvent,
                        ...payload,
                        category: selectedCategory ?? currentEvent.category
                    }
                    : currentEvent
            )));
            setEditingEvent(null);
            toast.success('Event updated successfully');
        } catch (requestError) {
            setEditError(getUpdateError(requestError));
        } finally {
            setSaving(false);
        }
    };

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
                                    <div className={styles.actionGroup}>
                                        <button
                                            type="button"
                                            className="btn btn-sm btn-outline-primary"
                                            style={{ borderRadius: '4px', fontSize: '0.75rem', padding: '0.2rem 0.5rem' }}
                                            onClick={() => openEditor(event)}
                                        >
                                            Edit
                                        </button>
                                        <button
                                            type="button"
                                            className="btn btn-sm btn-outline-danger"
                                            style={{ borderRadius: '4px', fontSize: '0.75rem', padding: '0.2rem 0.5rem' }}
                                            onClick={() => setDeleteDialog({ isOpen: true, eventId: event.id })}
                                        >
                                            Delete
                                        </button>
                                    </div>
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

            {editingEvent && (
                <div className={styles.modalBackdrop}>
                    <div
                        className={styles.editModal}
                        role="dialog"
                        aria-modal="true"
                        aria-labelledby="edit-event-title"
                    >
                        <div className={styles.modalHeader}>
                            <h3 id="edit-event-title">Edit event</h3>
                            <button
                                type="button"
                                className={styles.modalClose}
                                aria-label="Close event editor"
                                onClick={closeEditor}
                                disabled={saving}
                            >
                                ×
                            </button>
                        </div>

                        <form className={styles.editForm} onSubmit={submitEdit} noValidate>
                            {editError && (
                                <div className={styles.formError} role="alert">
                                    {editError}
                                </div>
                            )}

                            <label>
                                <span>Title</span>
                                <input
                                    ref={titleInputRef}
                                    name="title"
                                    type="text"
                                    required
                                    maxLength="200"
                                    value={editForm.title}
                                    onChange={updateEditField}
                                />
                            </label>

                            <label>
                                <span>Description</span>
                                <textarea
                                    name="description"
                                    maxLength="1000"
                                    rows="4"
                                    value={editForm.description}
                                    onChange={updateEditField}
                                ></textarea>
                            </label>

                            <div className={styles.formColumns}>
                                <label>
                                    <span>Date and time</span>
                                    <input
                                        name="date"
                                        type="datetime-local"
                                        required
                                        value={editForm.date}
                                        onChange={updateEditField}
                                    />
                                </label>

                                <label>
                                    <span>Category</span>
                                    <select
                                        name="categoryId"
                                        required
                                        disabled={categoriesLoading}
                                        value={editForm.categoryId}
                                        onChange={updateEditField}
                                    >
                                        <option value="">
                                            {categoriesLoading
                                                ? 'Loading categories...'
                                                : 'Select a category'}
                                        </option>
                                        {categories.map((category) => (
                                            <option key={category.id} value={category.id}>
                                                {category.name}
                                            </option>
                                        ))}
                                    </select>
                                </label>
                            </div>

                            <label>
                                <span>Location</span>
                                <input
                                    name="location"
                                    type="text"
                                    maxLength="200"
                                    value={editForm.location}
                                    onChange={updateEditField}
                                />
                            </label>

                            <p className={styles.imageNotice}>
                                The current cover image is preserved. Use the existing image
                                upload control after saving if you want to replace it.
                            </p>

                            <div className={styles.modalActions}>
                                <button type="button" onClick={closeEditor} disabled={saving}>
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className={styles.saveButton}
                                    disabled={saving || categoriesLoading}
                                >
                                    {saving ? 'Saving...' : 'Save changes'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};

export default AdminEvents;
