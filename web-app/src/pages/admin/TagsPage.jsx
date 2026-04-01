import { useState, useEffect } from 'react';
import { getTags, createTag, deleteTag } from '../../services/api';

export default function TagsPage() {
    const [tags, setTags] = useState([]);
    const [newTag, setNewTag] = useState('');
    const [loading, setLoading] = useState(true);

    const fetchTags = async () => {
        setLoading(true);
        try {
            const res = await getTags();
            setTags(res.data);
        } catch (err) {
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => { fetchTags(); }, []);

    const handleCreate = async (e) => {
        e.preventDefault();
        if (!newTag.trim()) return;
        try {
            await createTag(newTag.trim());
            setNewTag('');
            fetchTags();
        } catch (err) {
            alert(err.response?.data?.message || 'Failed to create tag');
        }
    };

    const handleDelete = async (id) => {
        if (!confirm('Delete this tag?')) return;
        await deleteTag(id);
        fetchTags();
    };

    return (
        <div className="page-container">
            <div className="page-header">
                <h1>Tag Manager</h1>
                <p className="page-subtitle">Create and manage tags for image categorization</p>
            </div>

            <form onSubmit={handleCreate} className="tag-create-form">
                <input
                    type="text"
                    value={newTag}
                    onChange={e => setNewTag(e.target.value)}
                    placeholder="Enter new tag name..."
                    className="tag-create-input"
                />
                <button type="submit" className="btn btn-primary">Create Tag</button>
            </form>

            {loading ? (
                <div className="loading-screen"><div className="spinner"></div></div>
            ) : tags.length === 0 ? (
                <div className="empty-state">
                    <h2>No Tags Yet</h2>
                    <p>Create tags to categorize your images!</p>
                </div>
            ) : (
                <div className="tags-list">
                    {tags.map(tag => (
                        <div key={tag.id} className="tag-item">
                            <div className="tag-info">
                                <span className="tag-name">{tag.name}</span>
                                <span className="tag-count">{tag.imageCount} image{tag.imageCount !== 1 ? 's' : ''}</span>
                            </div>
                            <button onClick={() => handleDelete(tag.id)} className="btn btn-danger btn-sm">Delete</button>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}
