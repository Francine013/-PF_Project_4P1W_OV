import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { getPacks } from '../services/api';

export default function PacksPage() {
    const [packs, setPacks] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const navigate = useNavigate();

    const fetchPacks = async () => {
        setLoading(true);
        try {
            const res = await getPacks(true);
            setPacks(res.data);
        } catch (err) {
            setError('Failed to load packs.');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => { fetchPacks(); }, []);

    const difficultyLabel = (count) => {
        if (count <= 2) return { text: 'Easy', className: 'diff-easy' };
        if (count <= 5) return { text: 'Medium', className: 'diff-medium' };
        return { text: 'Hard', className: 'diff-hard' };
    };

    const packColors = [
        'linear-gradient(135deg, #ff007f 0%, #ff7bac 100%)',
        'linear-gradient(135deg, #1a1a1a 0%, #333333 100%)',
        'linear-gradient(135deg, #ff2d55 0%, #ff5e7d 100%)',
        'linear-gradient(135deg, #000000 0%, #222222 100%)',
        'linear-gradient(135deg, #ff7bac 0%, #ffb3d1 100%)',
        'linear-gradient(135deg, #333333 0%, #1a1a1a 100%)',
    ];

    if (loading) return <div className="loading-screen"><div className="spinner"></div><p>Loading packs...</p></div>;

    return (
        <div className="page-container">
            <div className="page-header">
                <h1>Puzzle Packs</h1>
                <p className="page-subtitle">Choose a pack and start solving!</p>
                <button onClick={fetchPacks} className="btn btn-outline btn-sm">
                    Shuffle Packs
                </button>
            </div>

            {error && <div className="alert alert-error">{error}</div>}

            {packs.length === 0 ? (
                <div className="empty-state">
                    <h2>No Packs Available</h2>
                    <p>Check back soon for new puzzle packs!</p>
                </div>
            ) : (
                <div className="packs-grid">
                    {packs.map((pack, idx) => {
                        const diff = difficultyLabel(pack.puzzleCount);
                        return (
                            <div
                                key={pack.id}
                                className="pack-card"
                                onClick={() => navigate(`/play/${pack.id}`)}
                                style={{ '--pack-gradient': packColors[idx % packColors.length] }}
                            >
                                <div className="pack-card-bg" style={{ background: packColors[idx % packColors.length] }}></div>
                                <div className="pack-card-content">
                                    <h3>{pack.name}</h3>
                                    <p>{pack.description}</p>
                                    <div className="pack-meta">
                                        <span className="pack-count">{pack.puzzleCount} puzzles</span>
                                        <span className={`pack-diff ${diff.className}`}>{diff.text}</span>
                                    </div>
                                </div>
                                <div className="pack-card-action">
                                    <span className="play-btn">Play →</span>
                                </div>
                            </div>
                        );
                    })}
                </div>
            )}
        </div>
    );
}
