import { useState, useEffect } from 'react';
import { getCmsPacks, createPack, updatePack, deletePack, togglePublish } from '../../services/api';

export default function AdminPacksPage() {
    const [packs, setPacks] = useState([]);
    const [loading, setLoading] = useState(true);
    const [showForm, setShowForm] = useState(false);
    const [editId, setEditId] = useState(null);
    const [form, setForm] = useState({ name: '', description: '' });

    const fetchPacks = async () => {
        setLoading(true);
        try {
            const res = await getCmsPacks();
            setPacks(res.data);
        } catch (err) {
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => { fetchPacks(); }, []);

    const handleSubmit = async (e) => {
        e.preventDefault();
        try {
            if (editId) {
                await updatePack(editId, form);
            } else {
                await createPack(form);
            }
            setShowForm(false);
            setEditId(null);
            setForm({ name: '', description: '' });
            fetchPacks();
        } catch (err) {
            alert(err.response?.data?.message || 'Failed to save pack');
        }
    };

    const startEdit = (pack) => {
        setEditId(pack.id);
        setForm({ name: pack.name, description: pack.description });
        setShowForm(true);
    };

    const handleTogglePublish = async (id) => {
        try {
            await togglePublish(id);
            fetchPacks();
        } catch (err) {
            alert(err.response?.data?.message || 'Failed to toggle publish');
        }
    };

    const handleDelete = async (id) => {
        if (!confirm('Delete this pack and all its puzzles?')) return;
        await deletePack(id);
        fetchPacks();
    };

    return (
        <div className="page-container">
            <div className="page-header">
                <h1>Pack Manager</h1>
                <p className="page-subtitle">Create and publish puzzle packs</p>
                <button onClick={() => { setShowForm(!showForm); setEditId(null); setForm({ name: '', description: '' }); }} className="btn btn-primary">
                    {showForm ? 'Cancel' : 'New Pack'}
                </button>
            </div>

            {showForm && (
                <form onSubmit={handleSubmit} className="admin-form">
                    <div className="form-group">
                        <label>Pack Name *</label>
                        <input
                            type="text"
                            value={form.name}
                            onChange={e => setForm(p => ({ ...p, name: e.target.value }))}
                            placeholder="e.g. Animal Kingdom"
                            required
                        />
                    </div>
                    <div className="form-group">
                        <label>Description</label>
                        <textarea
                            value={form.description}
                            onChange={e => setForm(p => ({ ...p, description: e.target.value }))}
                            placeholder="Describe this pack..."
                            rows={3}
                        />
                    </div>
                    <button type="submit" className="btn btn-primary">
                        {editId ? 'Update Pack' : 'Create Pack'}
                    </button>
                </form>
            )}

            {loading ? (
                <div className="loading-screen"><div className="spinner"></div></div>
            ) : packs.length === 0 ? (
                <div className="empty-state">
                    <h2>No Packs Yet</h2>
                    <p>Create your first puzzle pack!</p>
                </div>
            ) : (
                <div className="packs-admin-list">
                    {packs.map(pack => (
                        <div key={pack.id} className="pack-admin-card">
                            <div className="pack-admin-info">
                                <h3>{pack.name}</h3>
                                <p>{pack.description}</p>
                                <div className="pack-admin-meta">
                                    <span>{pack.puzzleCount} puzzles</span>
                                    <span className={`status-badge ${pack.isPublished ? 'published' : 'draft'}`}>
                                        {pack.isPublished ? 'Published' : 'Draft'}
                                    </span>
                                </div>
                            </div>
                            <div className="pack-admin-actions">
                                <button
                                    onClick={() => handleTogglePublish(pack.id)}
                                    className={`btn btn-sm ${pack.isPublished ? 'btn-outline' : 'btn-success'}`}
                                >
                                    {pack.isPublished ? 'Unpublish' : 'Publish'}
                                </button>
                                <button onClick={() => startEdit(pack)} className="btn btn-outline btn-sm">Edit</button>
                                <button onClick={() => handleDelete(pack.id)} className="btn btn-danger btn-sm">Delete</button>
                            </div>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}
