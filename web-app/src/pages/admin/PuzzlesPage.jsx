import { useState, useEffect } from 'react';
import { getPuzzles, createPuzzle, deletePuzzle, getImages, getCmsPacks, getTags, RESOURCE_API } from '../../services/api';

export default function PuzzlesPage() {
    const [puzzles, setPuzzles] = useState([]);
    const [packs, setPacks] = useState([]);
    const [images, setImages] = useState([]);
    const [tags, setTags] = useState([]);
    const [loading, setLoading] = useState(true);
    const [showForm, setShowForm] = useState(false);
    const [filterPack, setFilterPack] = useState('');
    const [filterTag, setFilterTag] = useState('');

    // Form state
    const [form, setForm] = useState({
        packId: '',
        answerWord: '',
        hint: '',
        difficulty: 1,
        imageIds: []
    });

    const fetchData = async () => {
        setLoading(true);
        try {
            const [puzzleRes, packRes, imgRes, tagRes] = await Promise.all([
                getPuzzles(filterPack || undefined),
                getCmsPacks(),
                getImages(filterTag || undefined),
                getTags()
            ]);
            setPuzzles(puzzleRes.data);
            setPacks(packRes.data);
            setImages(imgRes.data);
            setTags(tagRes.data);
        } catch (err) {
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => { fetchData(); }, [filterPack, filterTag]);

    const toggleImage = (imgId) => {
        setForm(prev => {
            const ids = prev.imageIds.includes(imgId)
                ? prev.imageIds.filter(id => id !== imgId)
                : prev.imageIds.length < 4
                    ? [...prev.imageIds, imgId]
                    : prev.imageIds;
            return { ...prev, imageIds: ids };
        });
    };

    const handleCreate = async (e) => {
        e.preventDefault();
        if (form.imageIds.length !== 4) {
            alert('Please select exactly 4 images.');
            return;
        }
        try {
            await createPuzzle({
                packId: parseInt(form.packId),
                answerWord: form.answerWord,
                hint: form.hint || null,
                difficulty: form.difficulty,
                imageIds: form.imageIds
            });
            setShowForm(false);
            setForm({ packId: '', answerWord: '', hint: '', difficulty: 1, imageIds: [] });
            fetchData();
        } catch (err) {
            alert(err.response?.data?.message || 'Failed to create puzzle');
        }
    };

    const handleDelete = async (id) => {
        if (!confirm('Delete this puzzle?')) return;
        await deletePuzzle(id);
        fetchData();
    };

    return (
        <div className="page-container">
            <div className="page-header">
                <h1>Puzzle Manager</h1>
                <p className="page-subtitle">Create and manage puzzles</p>
                <button onClick={() => setShowForm(!showForm)} className="btn btn-primary">
                    {showForm ? 'Cancel' : 'New Puzzle'}
                </button>
            </div>

            {showForm && (
                <form onSubmit={handleCreate} className="admin-form puzzle-form">
                    <div className="form-row">
                        <div className="form-group">
                            <label>Pack *</label>
                            <select value={form.packId} onChange={e => setForm(p => ({ ...p, packId: e.target.value }))} required>
                                <option value="">Select a pack...</option>
                                {packs.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                            </select>
                        </div>
                        <div className="form-group">
                            <label>Answer Word *</label>
                            <input
                                type="text"
                                value={form.answerWord}
                                onChange={e => setForm(p => ({ ...p, answerWord: e.target.value }))}
                                placeholder="The answer"
                                required
                            />
                        </div>
                    </div>

                    <div className="form-row">
                        <div className="form-group">
                            <label>Hint (optional)</label>
                            <input
                                type="text"
                                value={form.hint}
                                onChange={e => setForm(p => ({ ...p, hint: e.target.value }))}
                                placeholder="A helpful hint..."
                            />
                        </div>
                        <div className="form-group">
                            <label>Difficulty (1-5)</label>
                            <input
                                type="range"
                                min="1"
                                max="5"
                                value={form.difficulty}
                                onChange={e => setForm(p => ({ ...p, difficulty: parseInt(e.target.value) }))}
                            />
                            <span className="range-value">Difficulty: {form.difficulty}</span>
                        </div>
                    </div>

                    <div className="image-picker">
                        <div className="picker-header">
                            <h3>Select 4 Images ({form.imageIds.length}/4)</h3>
                            <div className="picker-filter">
                                <label>Filter by tag:</label>
                                <select value={filterTag} onChange={e => setFilterTag(e.target.value)}>
                                    <option value="">All</option>
                                    {tags.map(t => <option key={t.id} value={t.name}>{t.name}</option>)}
                                </select>
                            </div>
                        </div>
                        <div className="picker-grid">
                            {images.map(img => (
                                <div
                                    key={img.id}
                                    className={`picker-item ${form.imageIds.includes(img.id) ? 'selected' : ''}`}
                                    onClick={() => toggleImage(img.id)}
                                >
                                    <img src={img.url.startsWith('http') ? img.url : `${RESOURCE_API}${img.url}`} alt={img.originalName} />
                                    {form.imageIds.includes(img.id) && (
                                        <span className="picker-number">{form.imageIds.indexOf(img.id) + 1}</span>
                                    )}
                                </div>
                            ))}
                        </div>
                    </div>

                    <button type="submit" className="btn btn-primary btn-full">Create Puzzle</button>
                </form>
            )}

            <div className="admin-toolbar">
                <div className="filter-section">
                    <label>Filter by pack:</label>
                    <select value={filterPack} onChange={e => setFilterPack(e.target.value)} className="filter-select">
                        <option value="">All Packs</option>
                        {packs.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                    </select>
                </div>
            </div>

            {loading ? (
                <div className="loading-screen"><div className="spinner"></div></div>
            ) : puzzles.length === 0 ? (
                <div className="empty-state">
                    <h2>No Puzzles Yet</h2>
                    <p>Create puzzles to fill your packs!</p>
                </div>
            ) : (
                <div className="puzzles-admin-list">
                    {puzzles.map(puzzle => (
                        <div key={puzzle.id} className="puzzle-admin-card">
                            <div className="puzzle-images-mini">
                                {puzzle.images.map((img, i) => (
                                    <img key={i} src={img.url.startsWith('http') ? img.url : `${RESOURCE_API}${img.url}`} alt={`Image ${i + 1}`} className="mini-image" />
                                ))}
                            </div>
                            <div className="puzzle-admin-info">
                                <h3 className="puzzle-answer">{puzzle.answerWord}</h3>
                                {puzzle.hint && <span className="puzzle-hint">Hint: {puzzle.hint}</span>}
                                <span className="puzzle-diff">Difficulty: {puzzle.difficulty}/5</span>
                            </div>
                            <button onClick={() => handleDelete(puzzle.id)} className="btn btn-danger btn-sm">Delete</button>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}
