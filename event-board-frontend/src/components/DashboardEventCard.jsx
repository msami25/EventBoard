import { useState } from 'react';
import { Link } from 'react-router-dom';
import { BACKEND_URL } from '../services/api';
import styles from '../pages/dashboard/UserDashboard.module.css';

const DashboardEventCard = ({ event, rsvpStatus }) => {
    const [imageFailed, setImageFailed] = useState(false);
    const eventDate = new Date(event.date);
    const hasValidDate = !Number.isNaN(eventDate.getTime());

    return (
        <article className={styles.card}>
            <div className={styles.imageContainer}>
                {event.imagePath && !imageFailed ? (
                    <img
                        src={`${BACKEND_URL}${event.imagePath}`}
                        alt=""
                        className={styles.image}
                        onError={() => setImageFailed(true)}
                    />
                ) : (
                    <div className={styles.imageFallback} aria-label="No event image available">
                        <i className="bi bi-image" aria-hidden="true"></i>
                    </div>
                )}
            </div>
            <div className={styles.cardBody}>
                <div className={styles.cardHeading}>
                    <h3>{event.title}</h3>
                    {rsvpStatus && (
                        <span className={`${styles.statusBadge} ${styles[`status${rsvpStatus}`]}`}>
                            {rsvpStatus}
                        </span>
                    )}
                </div>
                <dl className={styles.details}>
                    <div>
                        <dt>Date</dt>
                        <dd>
                            {hasValidDate
                                ? eventDate.toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' })
                                : 'Date unavailable'}
                        </dd>
                    </div>
                    <div>
                        <dt>Location</dt>
                        <dd>{event.location || 'Location TBD'}</dd>
                    </div>
                    <div>
                        <dt>Category</dt>
                        <dd>{event.category || 'Uncategorized'}</dd>
                    </div>
                </dl>
                {event.description && <p className={styles.description}>{event.description}</p>}
                <Link to={`/event/${event.eventId}`} className="btn btn-primary">
                    View Details
                </Link>
            </div>
        </article>
    );
};

export default DashboardEventCard;
