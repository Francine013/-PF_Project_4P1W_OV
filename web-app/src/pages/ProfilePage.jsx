import { useState, useEffect } from 'react';
import { getProgress } from '../services/api';
import { useAuth } from '../contexts/AuthContext';

export default function ProfilePage() {
    const { user } = useAuth();
    const [progress, setProgress] = useState(null);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        getProgress()
            .then(res => setProgress(res.data))
            .catch(() => { })
            .finally(() => setLoading(false));
    }, []);

    if (loading) return <div className="loading-screen"><div className="spinner"></div></div>;

    return (
        <div className="page-container">
            <div className="profile-header">
                <h1>{user?.email}</h1>
                <span className={`role-badge ${user?.role === 'admin' ? 'admin' : 'player'}`}>
                    {user?.role?.toUpperCase()}
                </span>
            </div>

            <div className="stats-grid">
                <div className="stat-card">
                    <div className="stat-value">{progress?.totalSolved || 0}</div>
                    <div className="stat-label">Puzzles Solved</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value">{progress?.totalAttempts || 0}</div>
                    <div className="stat-label">Total Attempts</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value">{progress?.totalScore || 0}</div>
                    <div className="stat-label">Total Score</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value">
                        {progress?.totalAttempts > 0
                            ? Math.round((progress.totalSolved / progress.totalAttempts) * 100) + '%'
                            : '—'}
                    </div>
                    <div className="stat-label">Accuracy</div>
                </div>
            </div>

            {progress?.recentPuzzles?.length > 0 && (
                <div className="recent-section">
                    <h2>Recent Activity</h2>
                    <div className="recent-list">
                        {progress.recentPuzzles.map((p, idx) => (
                            <div key={idx} className="recent-item">
                                <span className={`recent-status ${p.isSolved ? 'solved' : 'failed'}`}>
                                    {p.isSolved ? 'Solved' : 'Failed'}
                                </span>
                                <div className="recent-info">
                                    <span className="recent-pack">{p.packName}</span>
                                    <span className="recent-meta">{p.attempts} attempt{p.attempts !== 1 ? 's' : ''}</span>
                                </div>
                                {p.solvedAt && (
                                    <span className="recent-date">
                                        {new Date(p.solvedAt).toLocaleDateString()}
                                    </span>
                                )}
                            </div>
                        ))}
                    </div>
                </div>
            )}
        </div>
    );
}
