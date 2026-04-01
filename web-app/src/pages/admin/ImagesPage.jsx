import { useState, useEffect } from 'react';
import { getImages, uploadImage, deleteImage, addImageTag, removeImageTag, getTags, RESOURCE_API } from '../../services/api';

export default function ImagesPage() {
    const [images, setImages] = useState([]);
    const [tags, setTags] = useState([]);
    const [filterTag, setFilterTag] = useState('');
    const [loading, setLoading] = useState(true);
    const [uploading, setUploading] = useState(false);
    const [urlInput, setUrlInput] = useState('');
    const [tagInput, setTagInput] = useState({});

    const fetchData = async () => {
        setLoading(true);
        try {
            const [imgRes, tagRes] = await Promise.all([
                getImages(filterTag || undefined),
                getTags()
            ]);
            setImages(imgRes.data);
            setTags(tagRes.data);
        } catch (err) {
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => { fetchData(); }, [filterTag]);

    const handleFileUpload = async (e) => {
        const files = e.target.files;
        if (!files.length) return;
        setUploading(true);
        try {
            for (const file of files) {
                const formData = new FormData();
                formData.append('file', file);
                await uploadImage(formData);
            }
            fetchData();
        } catch (err) {
            alert(err.response?.data?.message || 'Upload failed');
        } finally {
            setUploading(false);
        }
    };

    const handleUrlUpload = async () => {
        if (!urlInput.trim()) return;
        setUploading(true);
        try {
            const formData = new FormData();
            formData.append('url', urlInput.trim());
            await uploadImage(formData);
            setUrlInput('');
            fetchData();
        } catch (err) {
            alert(err.response?.data?.message || 'Upload failed');
        } finally {
            setUploading(false);
        }
    };

    const handleDelete = async (id) => {
        if (!confirm('Delete this image?')) return;
        await deleteImage(id);
        fetchData();
    };

    const handleAddTag = async (imageId) => {
        const tag = tagInput[imageId]?.trim();
        if (!tag) return;
        try {
            await addImageTag(imageId, tag);
            setTagInput(prev => ({ ...prev, [imageId]: '' }));
            fetchData();
        } catch (err) {
            console.error(err);
        }
    };

    const handleRemoveTag = async (imageId, tagName) => {
        await removeImageTag(imageId, tagName);
        fetchData();
    };

    return (
        <div className="page-container">
            <div className="page-header">
                <h1>Image Library</h1>
                <p className="page-subtitle">Upload and manage images for puzzles</p>
            </div>

            <div className="admin-toolbar">
                <div className="upload-section">
                    <label className="btn btn-primary upload-btn">
                        {uploading ? <span className="spinner-sm"></span> : 'Upload Files'}
                        <input type="file" multiple accept="image/*" onChange={handleFileUpload} hidden />
                    </label>

                    <div className="url-upload">
                        <input
                            type="url"
                            value={urlInput}
                            onChange={e => setUrlInput(e.target.value)}
                            placeholder="Or paste image URL..."
                            className="url-input"
                        />
                        <button onClick={handleUrlUpload} className="btn btn-outline btn-sm" disabled={uploading}>
                            Add URL
                        </button>
                    </div>
                </div>

                <div className="filter-section">
                    <label>Filter by tag:</label>
                    <select value={filterTag} onChange={e => setFilterTag(e.target.value)} className="filter-select">
                        <option value="">All</option>
                        {tags.map(t => (
                            <option key={t.id} value={t.name}>{t.name} ({t.imageCount})</option>
                        ))}
                    </select>
                </div>
            </div>

            {loading ? (
                <div className="loading-screen"><div className="spinner"></div></div>
            ) : images.length === 0 ? (
                <div className="empty-state">
                    <h2>No Images Yet</h2>
                    <p>Upload some images to get started!</p>
                </div>
            ) : (
                <div className="images-admin-grid">
                    {images.map(img => (
                        <div key={img.id} className="image-admin-card">
                            <div className="image-preview">
                                <img src={img.url.startsWith('http') ? img.url : `${RESOURCE_API}${img.url}`} alt={img.originalName} />
                                <button onClick={() => handleDelete(img.id)} className="delete-overlay" title="Delete">Delete</button>
                            </div>
                            <div className="image-info">
                                <span className="image-name">{img.originalName}</span>
                                <div className="tag-chips">
                                    {img.tags.map(tag => (
                                        <span key={tag} className="tag-chip">
                                            {tag}
                                            <button onClick={() => handleRemoveTag(img.id, tag)} className="tag-remove">×</button>
                                        </span>
                                    ))}
                                    <div className="tag-add-inline">
                                        <input
                                            type="text"
                                            value={tagInput[img.id] || ''}
                                            onChange={e => setTagInput(prev => ({ ...prev, [img.id]: e.target.value }))}
                                            onKeyDown={e => e.key === 'Enter' && handleAddTag(img.id)}
                                            placeholder="+ tag"
                                            className="tag-input-sm"
                                        />
                                    </div>
                                </div>
                            </div>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}
