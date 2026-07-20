import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import DashboardEventCard from '../../components/DashboardEventCard';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import styles from './UserDashboard.module.css';

const UserDashboard = () => {
    const axiosPrivate = useAxiosPrivate();
    const [myEvents, setMyEvents] = useState([]);
    const [myRsvps, setMyRsvps] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const [reloadKey, setReloadKey] = useState(0);

    const retry = useCallback(() => setReloadKey((value) => value + 1), []);

    useEffect(() => {
        let cancelled = false;

        const loadDashboard = async () => {
            setLoading(true);
            setError('');

            try {
                const [eventsResponse, rsvpsResponse] = await Promise.all([
                    axiosPrivate.get('/users/me/events'),
                    axiosPrivate.get('/users/me/rsvps')
                ]);

                if (!cancelled) {
                    setMyEvents(Array.isArray(eventsResponse.data) ? eventsResponse.data : []);
                    setMyRsvps(Array.isArray(rsvpsResponse.data) ? rsvpsResponse.data : []);
                }
            } catch (requestError) {
                console.error('Failed to load user dashboard', requestError);
                if (!cancelled) {
                    setError('Could not load your dashboard. Please try again.');
                }
            } finally {
                if (!cancelled) {
                    setLoading(false);
                }
            }
        };

        loadDashboard();
        return () => {
            cancelled = true;
        };
    }, [axiosPrivate, reloadKey]);

    if (loading) {
        return (
            <div className={styles.statePanel}>
                <div className="spinner-border" role="status"></div>
                <p>Loading your dashboard...</p>
            </div>
        );
    }

    if (error) {
        return (
            <div className={styles.statePanel} role="alert">
                <p>{error}</p>
                <button type="button" className="btn btn-primary" onClick={retry}>Retry</button>
            </div>
        );
    }

    return (
        <div className={styles.dashboard}>
            <header className={styles.header}>
                <h1>My Dashboard</h1>
                <p>Your events and RSVP responses in one place.</p>
            </header>

            <section className={styles.section} aria-labelledby="my-events-heading">
                <h2 id="my-events-heading">My Events</h2>
                {myEvents.length === 0 ? (
                    <p className={styles.emptyState}>
                        You have not created any events yet.{' '}
                        <Link to="/events/create">Create your first event</Link>.
                    </p>
                ) : (
                    <div className={styles.grid}>
                        {myEvents.map((event) => (
                            <DashboardEventCard key={event.eventId} event={event} />
                        ))}
                    </div>
                )}
            </section>

            <section className={styles.section} aria-labelledby="my-rsvps-heading">
                <h2 id="my-rsvps-heading">My RSVPs</h2>
                {myRsvps.length === 0 ? (
                    <p className={styles.emptyState}>You have not responded to any events yet.</p>
                ) : (
                    <div className={styles.grid}>
                        {myRsvps.map((event) => (
                            <DashboardEventCard
                                key={event.eventId}
                                event={event}
                                rsvpStatus={event.response}
                            />
                        ))}
                    </div>
                )}
            </section>
        </div>
    );
};

export default UserDashboard;
