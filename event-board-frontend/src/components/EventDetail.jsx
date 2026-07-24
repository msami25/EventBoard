import { useEffect, useState } from "react";
import { useParams, Link } from "react-router-dom";
import { axiosPublic, BACKEND_URL } from "../services/api";
import WeatherWidget from "./WeatherWidget";
import RsvpControls from "./RsvpControls";
import "../App.css";

function EventDetail() {
  const { id } = useParams();

  const [event, setEvent] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    axiosPublic
      .get(`/Events/${id}`)
      .then((res) => {
        setEvent(res.data);
        setLoading(false);
      })
      .catch(() => {
        console.error('Failed to load event details');
        setError("Could not load event details.");
        setLoading(false);
      });
  }, [id]);

  if (loading) {
    return (
      <div className="container d-flex justify-content-center align-items-center" style={{ minHeight: "60vh" }}>
        <div className="text-center">
          <div className="spinner-border" role="status"></div>
          <p className="mt-3" style={{ color: "#6b7280", fontWeight: "500" }}>
            Loading event details...
          </p>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="container py-5">
        <div className="alert alert-danger">
          {error}
        </div>
      </div>
    );
  }

  if (!event) {
    return (
      <div className="container py-5">
        <div className="alert alert-warning text-center">
          Event not found.
        </div>
      </div>
    );
  }

  const eventDate = new Date(event.date);
  const formattedDate = eventDate.toLocaleDateString("en-US", {
    weekday: "long",
    month: "long",
    day: "numeric",
    year: "numeric"
  });

  const formattedTime = eventDate.toLocaleTimeString("en-US", {
    hour: "2-digit",
    minute: "2-digit"
  });

  return (
    <div className="container py-5">
      <div className="detail-card mx-auto" style={{ maxWidth: "700px" }}>
        {/* Header */}
        <div className="detail-header">
          <h1>{event.title}</h1>
          <span className="detail-badge">
            Event ID #{event.id}
          </span>
        </div>

        {/* Content */}
        <div className="detail-content" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: '2rem' }}>
          <div>
            {event.imagePath ? (
              <div className="mb-4 text-center">
                <img 
                  src={`${BACKEND_URL}${event.imagePath}`} 
                  alt={event.title} 
                  style={{ width: '100%', borderRadius: '12px', maxHeight: '400px', objectFit: 'cover', boxShadow: '0 10px 15px -3px rgba(0, 0, 0, 0.1)' }} 
                />
              </div>
            ) : (
              <div className="mb-4 d-flex align-items-center justify-content-center" style={{ width: '100%', height: '300px', background: '#f3f4f6', borderRadius: '12px', color: '#9ca3af', border: '2px dashed #d1d5db' }}>
                <div className="text-center">
                    <i className="bi bi-image" style={{ fontSize: '3rem', opacity: 0.5 }}></i>
                    <p className="mt-2" style={{ fontWeight: '500' }}>No Cover Image</p>
                </div>
              </div>
            )}
          </div>

          <div>
            <div className="info-row">
              <div className="info-label">Date</div>
              <div className="info-value">
                {formattedDate}
              </div>
            </div>

            <div className="info-row">
              <div className="info-label">Time</div>
              <div className="info-value">
                {formattedTime}
              </div>
            </div>
            
            <div className="info-row">
              <div className="info-label">Location</div>
              <div className="info-value">
                {event.location || "TBD"}
              </div>
            </div>
            
            <div className="info-row">
              <div className="info-label">Category</div>
              <div className="info-value">
                {event.category?.name || "Uncategorized"}
              </div>
            </div>

            <div className="info-row">
              <div className="info-label">Description</div>
              <div className="info-value">
                {event.description || "No description provided."}
              </div>
            </div>

            <div className="info-row">
              <div className="info-label">Created By</div>
              <div className="info-value">
                {event.organizer?.userName || "Unknown Organizer"}
              </div>
            </div>

            <WeatherWidget eventId={event.id} location={event.location} />
            <RsvpControls eventId={event.id} />
          </div>
        </div>

          {/* Actions */}
          <div className="detail-actions" style={{ marginTop: '2rem' }}>
            <Link
              to="/"
              className="btn btn-outline-secondary"
            >
              Back to Events
            </Link>
          </div>
      </div>
    </div>
  );
}

export default EventDetail;
