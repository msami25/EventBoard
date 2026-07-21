import { useEffect, useState } from "react";
import { axiosPublic } from "../services/api";

const WeatherWidget = ({ eventId, location }) => {
    const [result, setResult] = useState({
        eventId: null,
        weather: null,
        error: null
    });
    const [failedIconCode, setFailedIconCode] = useState(null);

    useEffect(() => {
        if (!eventId || !location) {
            return;
        }

        let active = true;

        const fetchWeather = async () => {
            try {
                const res = await axiosPublic.get(`/Events/${eventId}/weather`);
                if (!active) return;

                if (res.data.weather) {
                    setResult({ eventId, weather: res.data.weather, error: null });
                } else {
                    setResult({
                        eventId,
                        weather: null,
                        error: res.data.message || "Weather data unavailable."
                    });
                }
            } catch {
                if (active) {
                    setResult({
                        eventId,
                        weather: null,
                        error: "Could not load weather information."
                    });
                }
            }
        };

        fetchWeather();
        return () => {
            active = false;
        };
    }, [eventId, location]);

    if (!eventId || !location) return null;
    if (result.eventId !== eventId) {
        return <div className="weather-widget loading">Loading weather...</div>;
    }

    const { weather, error } = result;
    if (error) return <div className="weather-widget error">{error}</div>;
    if (!weather) return null;

    const description = weather.description?.trim() || "Current conditions unavailable";
    const iconCode = /^[0-9]{2}[dn]$/.test(weather.icon || "")
        ? weather.icon
        : null;
    const iconUrl = iconCode
        ? `https://openweathermap.org/img/wn/${iconCode}@2x.png`
        : null;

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
                {iconUrl && failedIconCode !== iconCode && (
                    <img
                        src={iconUrl}
                        alt={`${description} weather icon`}
                        width="64"
                        height="64"
                        onError={() => setFailedIconCode(iconCode)}
                    />
                )}
                <div style={{ fontSize: '2rem' }}>{Math.round(weather.temperature)}°C</div>
                <div>
                    <div>{description}</div>
                    <div style={{ fontSize: '0.875rem', opacity: 0.9 }}>Humidity: {weather.humidity}%</div>
                </div>
            </div>
        </div>
    );
};

export default WeatherWidget;
