import { useState, useRef } from 'react';
import useAxiosPrivate from '../hooks/useAxiosPrivate';

import { BACKEND_URL } from '../services/api';

const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/gif', 'image/webp'];
const MAX_SIZE_MB = 5;
const MAX_SIZE_BYTES = MAX_SIZE_MB * 1024 * 1024;

const ImageUpload = ({ eventId, currentImage, onUploadSuccess }) => {
    const [file, setFile] = useState(null);
    const [preview, setPreview] = useState(null);
    const [uploading, setUploading] = useState(false);
    const [error, setError] = useState('');
    const [success, setSuccess] = useState('');
    const fileInputRef = useRef(null);
    const axiosPrivate = useAxiosPrivate();

    const validateFile = (selectedFile) => {
        if (!ALLOWED_TYPES.includes(selectedFile.type)) {
            return `Unsupported format. Allowed: JPG, PNG, GIF, WebP.`;
        }
        if (selectedFile.size > MAX_SIZE_BYTES) {
            return `File too large (${(selectedFile.size / 1024 / 1024).toFixed(1)} MB). Maximum: ${MAX_SIZE_MB} MB.`;
        }
        return null;
    };

    const handleFileChange = (e) => {
        setError('');
        setSuccess('');
        const selectedFile = e.target.files?.[0];
        if (!selectedFile) return;

        const validationError = validateFile(selectedFile);
        if (validationError) {
            setError(validationError);
            setFile(null);
            setPreview(null);
            if (fileInputRef.current) fileInputRef.current.value = '';
            return;
        }

        setFile(selectedFile);

        // Generate preview
        const reader = new FileReader();
        reader.onloadend = () => setPreview(reader.result);
        reader.readAsDataURL(selectedFile);
    };

    const handleUpload = async () => {
        if (!file) {
            setError('Please select a file first.');
            return;
        }

        const formData = new FormData();
        formData.append('file', file);

        setUploading(true);
        setError('');
        setSuccess('');
        try {
            const response = await axiosPrivate.post(`/Events/${eventId}/upload-image`, formData);
            setSuccess('Image uploaded successfully!');
            onUploadSuccess(response.data.imagePath);
            setFile(null);
            setPreview(null);
            if (fileInputRef.current) fileInputRef.current.value = '';
        } catch (err) {
            console.error('Upload failed', err);
            setError(err.response?.data?.message || 'Failed to upload image.');
        } finally {
            setUploading(false);
        }
    };

    const displayImage = preview || (currentImage ? `${BACKEND_URL}${currentImage}` : null);

    return (
        <div style={{ 
            marginTop: '0.75rem', 
            padding: '1rem', 
            border: '1px solid #e5e7eb', 
            borderRadius: '8px', 
            background: '#ffffff'
        }}>
            <h6 style={{ marginBottom: '0.75rem', color: '#111827', fontSize: '0.8rem', fontWeight: '600' }}>
                <i className="bi bi-image" style={{ marginRight: '0.4rem', color: '#4b5563' }}></i>
                Cover Image
            </h6>
            
            {displayImage && (
                <div style={{ marginBottom: '0.75rem', borderRadius: '6px', overflow: 'hidden', border: '1px solid #e5e7eb' }}>
                    <img 
                        src={displayImage} 
                        alt="Event cover" 
                        style={{ height: '120px', width: '100%', objectFit: 'cover', display: 'block' }} 
                    />
                </div>
            )}

            <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
                <input 
                    type="file" 
                    accept=".jpg,.jpeg,.png,.gif,.webp" 
                    onChange={handleFileChange} 
                    ref={fileInputRef}
                    className="form-control form-control-sm"
                    style={{ flex: 1, fontSize: '0.8rem' }}
                />
                <button 
                    onClick={handleUpload} 
                    disabled={!file || uploading}
                    className="btn btn-sm"
                    style={{ 
                        background: '#111827', 
                        color: 'white',
                        border: 'none',
                        padding: '0.35rem 0.85rem',
                        borderRadius: '4px',
                        fontWeight: '500',
                        fontSize: '0.8rem'
                    }}
                >
                    {uploading ? (
                        <><span className="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span>Uploading</>
                    ) : 'Upload'}
                </button>
            </div>
            {error && <div style={{ color: '#dc2626', fontSize: '0.78rem', marginTop: '0.5rem', fontWeight: '500' }}>
                <i className="bi bi-exclamation-circle me-1"></i>{error}
            </div>}
            {success && <div style={{ color: '#16a34a', fontSize: '0.78rem', marginTop: '0.5rem', fontWeight: '500' }}>
                <i className="bi bi-check-circle me-1"></i>{success}
            </div>}
            <div style={{ color: '#9ca3af', fontSize: '0.7rem', marginTop: '0.4rem' }}>
                JPG, PNG, GIF, WebP · Max 5 MB
            </div>
        </div>
    );
};

export default ImageUpload;
