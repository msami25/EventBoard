import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
    Bar,
    BarChart,
    CartesianGrid,
    ResponsiveContainer,
    Tooltip,
    XAxis,
    YAxis
} from 'recharts';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import styles from './AdminDashboard.module.css';

const truncateTitle = (value, maximumLength = 24) => (
    value.length > maximumLength
        ? `${value.slice(0, maximumLength - 1)}…`
        : value
);

const formatDate = (value) => {
    if (!value) return 'Date unavailable';

    const date = new Date(value);
    return Number.isNaN(date.getTime())
        ? 'Date unavailable'
        : date.toLocaleString([], {
            dateStyle: 'medium',
            timeStyle: 'short'
        });
};

const StatCard = ({ label, value, icon, tone }) => (
    <div className={styles.statCard}>
        <div className={`${styles.statIcon} ${styles[tone]}`} aria-hidden="true">
            <i className={`bi ${icon}`}></i>
        </div>
        <div>
            <p className={styles.statLabel}>{label}</p>
            <p className={styles.statValue}>{value}</p>
        </div>
    </div>
);

const AdminDashboard = () => {
    const [statistics, setStatistics] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const [bookingTallies, setBookingTallies] = useState([]);
    const [chartLoading, setChartLoading] = useState(true);
    const [chartError, setChartError] = useState('');
    const [retryToken, setRetryToken] = useState(0);
    const axiosPrivate = useAxiosPrivate();

    useEffect(() => {
        let active = true;

        const fetchStatistics = async () => {
            setLoading(true);
            setError('');

            try {
                const response = await axiosPrivate.get('/admin/statistics');
                if (active) setStatistics(response.data);
            } catch {
                if (active) {
                    setError('Dashboard statistics could not be loaded. Please try again.');
                }
            } finally {
                if (active) setLoading(false);
            }
        };

        fetchStatistics();
        return () => {
            active = false;
        };
    }, [axiosPrivate, retryToken]);

    useEffect(() => {
        let active = true;

        const fetchBookingTallies = async () => {
            setChartLoading(true);
            setChartError('');

            try {
                const response = await axiosPrivate.get('/Reports/booking-tallies', {
                    params: {
                        startDate: new Date(0).toISOString(),
                        endDate: new Date().toISOString()
                    }
                });

                if (active) {
                    setBookingTallies(Array.isArray(response.data) ? response.data : []);
                }
            } catch (requestError) {
                if (!active) return;

                const status = requestError.response?.status;
                if (status === 401) {
                    setChartError('Your session has expired. Please sign in again.');
                } else if (status === 403) {
                    setChartError('Administrator access is required to view booking analytics.');
                } else {
                    setChartError('Booking analytics could not be loaded. Please try again.');
                }
            } finally {
                if (active) setChartLoading(false);
            }
        };

        fetchBookingTallies();
        return () => {
            active = false;
        };
    }, [axiosPrivate, retryToken]);

    if (loading) {
        return <div className={styles.stateMessage}>Loading dashboard statistics...</div>;
    }

    if (error) {
        return (
            <div className={styles.errorState} role="alert">
                <p>{error}</p>
                <button
                    type="button"
                    className={styles.retryButton}
                    onClick={() => setRetryToken((value) => value + 1)}
                >
                    Retry
                </button>
            </div>
        );
    }

    if (!statistics) return null;

    const { users, events, rsvps, recentActivity } = statistics;
    const cards = [
        ['Total Users', users.total, 'bi-people', 'indigo'],
        ['Active Users', users.active, 'bi-person-check', 'green'],
        ['Disabled Users', users.disabled, 'bi-person-x', 'red'],
        ['Administrators', users.administrators, 'bi-shield-check', 'slate'],
        ['Total Events', events.total, 'bi-calendar-event', 'pink'],
        ['Upcoming Events', events.upcoming, 'bi-calendar2-week', 'blue'],
        ['Past Events', events.past, 'bi-calendar2-x', 'slate'],
        ['Total RSVPs', rsvps.total, 'bi-ticket-perforated', 'green']
    ];
    const responses = [
        ['Yes', rsvps.yes, 'yesBar'],
        ['Maybe', rsvps.maybe, 'maybeBar'],
        ['No', rsvps.no, 'noBar']
    ];
    const isEmpty = users.total === 0 && events.total === 0 && rsvps.total === 0;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <div>
                    <h2 className={styles.pageTitle}>Dashboard Overview</h2>
                    <p className={styles.pageSubtitle}>Current EventBoard activity at a glance.</p>
                </div>
            </div>

            {isEmpty && (
                <div className={styles.emptyState}>No dashboard activity is available yet.</div>
            )}

            <div className={styles.statsGrid}>
                {cards.map(([label, value, icon, tone]) => (
                    <StatCard
                        key={label}
                        label={label}
                        value={value}
                        icon={icon}
                        tone={tone}
                    />
                ))}
            </div>

            <section className={`${styles.panel} ${styles.chartPanel}`}>
                <h3 className={styles.panelTitle}>Booking Analytics by Event</h3>
                {chartLoading ? (
                    <p className={styles.panelEmpty}>Loading booking analytics...</p>
                ) : chartError ? (
                    <div className={styles.chartError} role="alert">
                        <p>{chartError}</p>
                        <button
                            type="button"
                            className={styles.retryButton}
                            onClick={() => setRetryToken((value) => value + 1)}
                        >
                            Retry
                        </button>
                    </div>
                ) : bookingTallies.length === 0 ? (
                    <p className={styles.panelEmpty}>No booking data is available yet.</p>
                ) : (
                    <div
                        className={styles.chartContainer}
                        aria-label="Booking counts by event"
                    >
                        <ResponsiveContainer width="100%" height="100%">
                            <BarChart
                                data={bookingTallies}
                                layout="vertical"
                                margin={{ top: 8, right: 24, bottom: 8, left: 8 }}
                            >
                                <CartesianGrid strokeDasharray="3 3" horizontal={false} />
                                <XAxis type="number" allowDecimals={false} />
                                <YAxis
                                    dataKey="title"
                                    type="category"
                                    width={170}
                                    tickFormatter={(title) => truncateTitle(title)}
                                />
                                <Tooltip
                                    formatter={(value) => [value, 'Bookings']}
                                    labelFormatter={(title) => title}
                                />
                                <Bar
                                    dataKey="rsvpCount"
                                    name="Bookings"
                                    fill="#4f46e5"
                                    radius={[0, 5, 5, 0]}
                                />
                            </BarChart>
                        </ResponsiveContainer>
                    </div>
                )}
            </section>

            <div className={styles.dashboardGrid}>
                <section className={styles.panel}>
                    <h3 className={styles.panelTitle}>RSVP Responses</h3>
                    <div className={styles.responseList}>
                        {responses.map(([label, count, barClass]) => {
                            const percentage = rsvps.total === 0
                                ? 0
                                : Math.round((count / rsvps.total) * 100);

                            return (
                                <div key={label} className={styles.responseItem}>
                                    <div className={styles.responseHeader}>
                                        <span>{label}</span>
                                        <strong>{count}</strong>
                                    </div>
                                    <div
                                        className={styles.barTrack}
                                        role="progressbar"
                                        aria-label={`${label} RSVPs`}
                                        aria-valuenow={percentage}
                                        aria-valuemin="0"
                                        aria-valuemax="100"
                                    >
                                        <span
                                            className={`${styles.barFill} ${styles[barClass]}`}
                                            style={{ width: `${percentage}%` }}
                                        ></span>
                                    </div>
                                </div>
                            );
                        })}
                    </div>
                </section>

                <section className={styles.panel}>
                    <h3 className={styles.panelTitle}>Recent RSVP Activity</h3>
                    {recentActivity.recentRsvps.length === 0 ? (
                        <p className={styles.panelEmpty}>No RSVP activity yet.</p>
                    ) : (
                        <ul className={styles.activityList}>
                            {recentActivity.recentRsvps.map((rsvp, index) => (
                                <li key={`${rsvp.eventId}-${rsvp.respondedAt}-${index}`}>
                                    <div>
                                        <strong>{rsvp.userDisplayName}</strong>
                                        <span> responded {rsvp.response} to </span>
                                        <Link to={`/event/${rsvp.eventId}`}>{rsvp.eventTitle}</Link>
                                    </div>
                                    <time dateTime={rsvp.respondedAt}>{formatDate(rsvp.respondedAt)}</time>
                                </li>
                            ))}
                        </ul>
                    )}
                </section>

                <section className={styles.panel}>
                    <h3 className={styles.panelTitle}>Next Upcoming Events</h3>
                    {recentActivity.upcomingEvents.length === 0 ? (
                        <p className={styles.panelEmpty}>No upcoming events.</p>
                    ) : (
                        <ul className={styles.activityList}>
                            {recentActivity.upcomingEvents.map((event) => (
                                <li key={event.eventId}>
                                    <div>
                                        <Link to={`/event/${event.eventId}`}><strong>{event.title}</strong></Link>
                                        {event.location && <span> · {event.location}</span>}
                                    </div>
                                    <time dateTime={event.date}>{formatDate(event.date)}</time>
                                </li>
                            ))}
                        </ul>
                    )}
                </section>
            </div>
        </div>
    );
};

export default AdminDashboard;
