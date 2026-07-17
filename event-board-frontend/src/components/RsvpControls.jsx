import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { useAuth } from '../context/AuthContext';
import useAxiosPrivate from '../hooks/useAxiosPrivate';

const RESPONSES = [
    { value: 'Yes', className: 'success' },
    { value: 'Maybe', className: 'warning' },
    { value: 'No', className: 'danger' }
];

const EMPTY_COUNTS = { yesCount: 0, maybeCount: 0, noCount: 0 };

const RsvpControls = ({ eventId }) => {
    const { auth, loading: authLoading } = useAuth();
    const axiosPrivate = useAxiosPrivate();
    const [selection, setSelection] = useState(null);
    const [counts, setCounts] = useState(EMPTY_COUNTS);
    const [loading, setLoading] = useState(true);
    const [submitting, setSubmitting] = useState(false);
    const [error, setError] = useState('');

    useEffect(() => {
        if (authLoading || !auth?.accessToken) {
            setLoading(false);
            return;
        }

        let cancelled = false;

        const loadRsvp = async () => {
            setLoading(true);
            setError('');

            try {
                const [currentResponse, countsResponse] = await Promise.all([
                    axiosPrivate.get(`/events/${eventId}/rsvp`),
                    axiosPrivate.get(`/events/${eventId}/rsvp/counts`)
                ]);

                if (!cancelled) {
                    setSelection(currentResponse.data.response);
                    setCounts(countsResponse.data);
                }
            } catch (requestError) {
                console.error('Failed to load RSVP information', requestError);
                if (!cancelled) {
                    setError('Could not load RSVP information.');
                }
            } finally {
                if (!cancelled) {
                    setLoading(false);
                }
            }
        };

        loadRsvp();
        return () => {
            cancelled = true;
        };
    }, [auth?.accessToken, authLoading, axiosPrivate, eventId]);

    if (authLoading || !auth?.accessToken) {
        return null;
    }

    const submitRsvp = async (response) => {
        setSubmitting(true);
        setError('');

        try {
            const result = await axiosPrivate.put(`/events/${eventId}/rsvp`, { response });
            setSelection(result.data.rsvp.response);
            setCounts(result.data.counts);
            toast.success(`RSVP updated to ${response}`);
        } catch (requestError) {
            console.error('Failed to update RSVP', requestError);
            setError('Could not update your RSVP. Please try again.');
        } finally {
            setSubmitting(false);
        }
    };

    if (loading) {
        return <div className="mt-4 text-muted">Loading RSVPs...</div>;
    }

    return (
        <section className="mt-4 p-3 border rounded" aria-labelledby="rsvp-heading">
            <h5 id="rsvp-heading" className="mb-3">Will you attend?</h5>
            <div className="d-flex flex-wrap gap-2">
                {RESPONSES.map(({ value, className }) => {
                    const selected = selection === value;
                    const countKey = `${value.toLowerCase()}Count`;

                    return (
                        <button
                            key={value}
                            type="button"
                            className={`btn btn-${selected ? '' : 'outline-'}${className}`}
                            aria-pressed={selected}
                            disabled={submitting}
                            onClick={() => submitRsvp(value)}
                        >
                            {value} <span className="badge text-bg-light ms-1">{counts[countKey] ?? 0}</span>
                        </button>
                    );
                })}
            </div>
            {error && <div className="text-danger small mt-2" role="alert">{error}</div>}
        </section>
    );
};

export default RsvpControls;
