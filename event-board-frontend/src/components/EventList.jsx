import { useEffect, useState, useMemo } from "react";
import { Link } from "react-router-dom";
import { axiosPublic, BACKEND_URL } from "../services/api";
import "../App.css";

function EventList() {
  const [events, setEvents] = useState([]);
  const [search, setSearch] = useState("");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    axiosPublic
      .get('/Events')
      .then((res) => {
        setEvents(res.data);
      })
      .catch((err) => {
        console.error(err);
        setError(
          "Could not load events. Make sure the API is running."
        );
      })
      .finally(() => {
        setLoading(false);
      });
  }, []);

  const filteredEvents = useMemo(() => {
    return events.filter((event) =>
      event.title
        .toLowerCase()
        .includes(search.toLowerCase())
    );
  }, [events, search]);

  if (loading) {
    return (
      <div className="container-fluid event-list-shell d-flex justify-content-center align-items-center" style={{ minHeight: "60vh" }}>
        <div className="text-center">
          <div className="spinner-border" role="status"></div>
          <p className="mt-3" style={{ color: "#6b7280", fontWeight: "500" }}>
            Loading events...
          </p>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="container-fluid event-list-shell py-5">
        <div className="alert alert-danger">
          {error}
        </div>
      </div>
    );
  }

  return (
    <div className="container-fluid event-list-shell py-5">
      {/* Header */}
      <div className="text-center mb-5">
        <h1 className="page-title">Event Board</h1>
        <p className="page-subtitle">
          Discover and manage upcoming events
        </p>
      </div>

      {/* Search */}
      <div style={{ maxWidth: "500px", margin: "0 auto 3rem" }}>
        <input
          type="text"
          className="form-control search-box"
          placeholder="Search events by title..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          style={{ width: "100%" }}
        />
      </div>

      {/* Stats Card */}
      <div style={{ maxWidth: "280px", margin: "0 auto 3.5rem" }}>
        <div className="stats-card">
          <div className="event-count">
            {filteredEvents.length}
          </div>
          <div>Events Found</div>
        </div>
      </div>

      {/* Event Grid */}
      {filteredEvents.length === 0 ? (
        <div className="alert alert-info text-center" style={{ maxWidth: "500px", margin: "0 auto" }}>
          No events found. Try adjusting your search.
        </div>
      ) : (
        <div className="row g-4">
          {filteredEvents.map((event) => (
            <div
              className="col-12 col-md-6 col-xl-4 col-xxl-3"
              key={event.id}
            >
              <div className="card event-card">
                <div className="card-img-container" style={{ height: '180px', overflow: 'hidden' }}>
                  {event.imagePath ? (
                    <img 
                      src={`${BACKEND_URL}${event.imagePath}`} 
                      className="card-img-top" 
                      alt={event.title}
                      style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                    />
                  ) : (
                    <div className="d-flex align-items-center justify-content-center" style={{ height: '100%', background: '#f3f4f6', color: '#9ca3af' }}>
                      <i className="bi bi-image" style={{ fontSize: '2.5rem', opacity: 0.5 }}></i>
                    </div>
                  )}
                </div>
                <div className="card-body">
                  <h4 className="card-title">
                    {event.title}
                  </h4>

                  <span className="event-date">
                    {new Date(
                      event.date
                    ).toLocaleDateString("en-US", {
                      month: "short",
                      day: "numeric",
                      year: "numeric"
                    })}
                  </span>

                  <p className="event-description">
                    {event.description || "No description provided."}
                  </p>

                  <Link
                    to={`/event/${event.id}`}
                    className="btn btn-primary"
                  >
                    View Details
                  </Link>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export default EventList;
