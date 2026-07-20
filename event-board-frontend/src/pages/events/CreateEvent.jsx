import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { toast } from 'react-hot-toast';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import { axiosPublic } from '../../services/api';
import styles from './CreateEvent.module.css';

const ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/gif', 'image/webp'];
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;

const getApiError = (error) => {
    const data = error.response?.data;
    if (typeof data?.message === 'string') return data.message;

    const validationMessage = data?.errors && Object.values(data.errors)
        .flat()
        .find((message) => typeof message === 'string');
    return validationMessage || 'The event could not be created. Please try again.';
};

const CreateEvent = () => {
    const axiosPrivate = useAxiosPrivate();
    const navigate = useNavigate();
    const fileInputRef = useRef(null);
    const [categories, setCategories] = useState([]);
    const [categoriesLoading, setCategoriesLoading] = useState(true);
    const [submitting, setSubmitting] = useState(false);
    const [error, setError] = useState('');
    const [image, setImage] = useState(null);
    const [preview, setPreview] = useState('');
    const [form, setForm] = useState({
        title: '',
        description: '',
        date: '',
        location: '',
        categoryId: ''
    });

    useEffect(() => {
        let active = true;

        axiosPublic.get('/Categories')
            .then((response) => {
                if (active) setCategories(Array.isArray(response.data) ? response.data : []);
            })
            .catch(() => {
                if (active) setError('Categories could not be loaded. Please reload the page.');
            })
            .finally(() => {
                if (active) setCategoriesLoading(false);
            });

        return () => {
            active = false;
        };
    }, []);

    const updateField = (event) => {
        const { name, value } = event.target;
        setForm((current) => ({ ...current, [name]: value }));
    };

    const selectImage = (event) => {
        setError('');
        const selected = event.target.files?.[0];
        if (!selected) {
            setImage(null);
            setPreview('');
            return;
        }

        if (!ALLOWED_IMAGE_TYPES.includes(selected.type)) {
            setError('Choose a JPG, PNG, GIF, or WebP image.');
            event.target.value = '';
            setImage(null);
            setPreview('');
            return;
        }

        if (selected.size > MAX_IMAGE_BYTES) {
            setError('The image must be 5 MB or smaller.');
            event.target.value = '';
            setImage(null);
            setPreview('');
            return;
        }

        setImage(selected);
        const reader = new FileReader();
        reader.onload = () => setPreview(typeof reader.result === 'string' ? reader.result : '');
        reader.readAsDataURL(selected);
    };

    const submit = async (event) => {
        event.preventDefault();
        if (submitting) return;

        const title = form.title.trim();
        const description = form.description.trim();
        const location = form.location.trim();
        const eventDate = new Date(form.date);

        if (!title || !description || !location || !form.categoryId || !image) {
            setError('Complete every field and choose an event image.');
            return;
        }
        if (Number.isNaN(eventDate.getTime()) || eventDate <= new Date()) {
            setError('Choose a valid future date and time.');
            return;
        }

        const payload = new FormData();
        payload.append('title', title);
        payload.append('description', description);
        payload.append('date', eventDate.toISOString());
        payload.append('location', location);
        payload.append('categoryId', form.categoryId);
        payload.append('image', image);

        setSubmitting(true);
        setError('');
        try {
            const response = await axiosPrivate.post('/Events', payload);
            toast.success('Event created successfully');
            navigate(`/event/${response.data.id}`);
        } catch (requestError) {
            setError(getApiError(requestError));
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <main className={styles.page}>
            <div className={styles.header}>
                <h1>Create Event</h1>
                <p>Share a community event with everyone on EventBoard.</p>
            </div>

            <form className={styles.form} onSubmit={submit} noValidate>
                {error && <div className={styles.error} role="alert">{error}</div>}

                <label>
                    <span>Title</span>
                    <input
                        name="title"
                        type="text"
                        required
                        maxLength="200"
                        value={form.title}
                        onChange={updateField}
                    />
                </label>

                <label>
                    <span>Description</span>
                    <textarea
                        name="description"
                        required
                        maxLength="1000"
                        rows="5"
                        value={form.description}
                        onChange={updateField}
                    ></textarea>
                </label>

                <div className={styles.twoColumns}>
                    <label>
                        <span>Date and time</span>
                        <input
                            name="date"
                            type="datetime-local"
                            required
                            value={form.date}
                            onChange={updateField}
                        />
                    </label>

                    <label>
                        <span>Category</span>
                        <select
                            name="categoryId"
                            required
                            disabled={categoriesLoading}
                            value={form.categoryId}
                            onChange={updateField}
                        >
                            <option value="">
                                {categoriesLoading ? 'Loading categories...' : 'Select a category'}
                            </option>
                            {categories.map((category) => (
                                <option key={category.id} value={category.id}>{category.name}</option>
                            ))}
                        </select>
                    </label>
                </div>

                <label>
                    <span>Location</span>
                    <input
                        name="location"
                        type="text"
                        required
                        maxLength="200"
                        value={form.location}
                        onChange={updateField}
                    />
                </label>

                <label>
                    <span>Event image</span>
                    <input
                        ref={fileInputRef}
                        type="file"
                        required
                        accept=".jpg,.jpeg,.png,.gif,.webp"
                        onChange={selectImage}
                    />
                    <small>JPG, PNG, GIF, or WebP · maximum 5 MB</small>
                </label>

                {preview && (
                    <div className={styles.preview}>
                        <img src={preview} alt="Selected event preview" />
                        <span>{image?.name}</span>
                    </div>
                )}

                <div className={styles.actions}>
                    <button type="submit" disabled={submitting || categoriesLoading}>
                        {submitting ? 'Creating event...' : 'Create Event'}
                    </button>
                    <Link to="/dashboard">Cancel</Link>
                </div>
            </form>
        </main>
    );
};

export default CreateEvent;
