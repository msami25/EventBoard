import { useEffect, useState } from "react";
import { axiosPublic } from "../services/api";

const WeatherWidget = ({ eventId, location }) => {
    const [weather, setWeather] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);

    useEffect(() => {
        if (!eventId || !location) {
            setLoading(false);
            return;
        }

        const fetchWeather = async () => {
            try {
                const res = await axiosPublic.get(`/Events/${eventId}/weather`);
                if (res.data.weather) {
                    setWeather(res.data.weather);
                } else {
                    setError(res.data.message || "Weather data unavailable.");
                }
            } catch (err) {
                console.error("Failed to fetch weather", err);
                setError("Could not load weather information.");
            } finally {
                setLoading(false);
            }
        };

        fetchWeather();
    }, [eventId, location]);

    if (loading) return <div className="weather-widget loading">Loading weather...</div>;
    if (error) return <div className="weather-widget error">{error}</div>;
    if (!weather) return null;

    return (
        <div className="weather-widget" style={{ 
            background: 'linear-gradient(to right, #3b82f6, #06b6d4)', 
            color: 'white', 
            padding: '1rem', 
            borderRadius: '12px',
            marginTop: '1.5rem',
            boxShadow: '0 4px 6px rgba(0,0,0,0.1)'
        }}>
            <h5 style={{ margin: '0 0 0.5rem 0', fontWeight: 'bold' }}>Weather in {location}</h5>
            <div style={{ display: 'flex', alignItems: 'center', gap: '1rem' }}>
                <div style={{ fontSize: '2rem' }}>{Math.round(weather.temperature)}°C</div>
                <div>
                    <div>{weather.condition}</div>
                    <div style={{ fontSize: '0.875rem', opacity: 0.9 }}>Humidity: {weather.humidity}%</div>
                </div>
            </div>
        </div>
    );
};

export default WeatherWidget;
