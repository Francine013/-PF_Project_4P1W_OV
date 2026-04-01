import { useState, useEffect, useRef } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { getNextPuzzle, submitGuess, getPack, restartPack, RESOURCE_API } from '../services/api';

export default function PlayPage() {
    const { packId } = useParams();
    const navigate = useNavigate();
    const [puzzle, setPuzzle] = useState(null);
    const [pack, setPack] = useState(null);
    const [guessArray, setGuessArray] = useState([]);
    const [result, setResult] = useState(null);
    const [loading, setLoading] = useState(true);
    const [submitting, setSubmitting] = useState(false);
    const [completed, setCompleted] = useState(false);
    const [score, setScore] = useState(0);
    const [shake, setShake] = useState(false);
    const [shuffledLetters, setShuffledLetters] = useState([]);
    const inputRefs = useRef([]);

    const fetchPuzzle = async () => {
        setLoading(true);
        setResult(null);
        try {
            const [puzzleRes, packRes] = await Promise.all([
                getNextPuzzle(packId),
                getPack(packId)
            ]);

            if (puzzleRes.data.completed) {
                if (puzzleRes.data.score !== undefined) {
                    setScore(puzzleRes.data.score);
                }
                setCompleted(true);
            } else {
                const p = puzzleRes.data;
                setPuzzle(p);
                setGuessArray(new Array(p.answerLength).fill(''));
                
                // Initialize shuffled letters: { char, isUsed }
                const letters = p.scrambledLetters.split('').map((char, index) => ({
                    id: index,
                    char: char.toUpperCase(),
                    isUsed: false
                }));
                setShuffledLetters(letters);
                
                inputRefs.current = new Array(p.answerLength).fill(null);
                setCompleted(false);
            }
            setPack(packRes.data);
        } catch (err) {
            if (err.response?.status === 404) {
                setCompleted(true);
            }
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => { fetchPuzzle(); }, [packId]);

    useEffect(() => {
        if (!loading && !result && inputRefs.current[0]) {
            inputRefs.current[0].focus();
        }
    }, [loading, result, puzzle]);

    const handleCharChange = (index, value) => {
        const char = value.slice(-1).toUpperCase();
        if (char && !/^[A-Z0-9]$/.test(char)) return;

        const newGuess = [...guessArray];
        newGuess[index] = char;
        setGuessArray(newGuess);

        // Move to next input if value is entered
        if (char && index < guessArray.length - 1) {
            inputRefs.current[index + 1].focus();
        }
    };

    const handleKeyDown = (index, e) => {
        if (e.key === 'Backspace' && !guessArray[index] && index > 0) {
            handleInputClick(index - 1);
        }
    };

    const handleLetterClick = (letterObj) => {
        if (letterObj.isUsed || !!result) return;

        const firstEmptyIndex = guessArray.findIndex(char => char === '');
        if (firstEmptyIndex === -1) return;

        // Update guess array
        const newGuess = [...guessArray];
        newGuess[firstEmptyIndex] = letterObj.char;
        setGuessArray(newGuess);

        // Mark letter as used and link to index
        setShuffledLetters(prev => prev.map(l => 
            l.id === letterObj.id ? { ...l, isUsed: true, usedAt: firstEmptyIndex } : l
        ));

        // Focus next if exists
        if (firstEmptyIndex < guessArray.length - 1) {
            inputRefs.current[firstEmptyIndex + 1]?.focus();
        }
    };

    const handleInputClick = (index) => {
        if (!!result || !guessArray[index]) return;

        // Free the letter in shuffledLetters
        setShuffledLetters(prev => prev.map(l => 
            (l.isUsed && l.usedAt === index) ? { ...l, isUsed: false, usedAt: null } : l
        ));

        // Clear the input
        const newGuess = [...guessArray];
        newGuess[index] = '';
        setGuessArray(newGuess);
        
        inputRefs.current[index]?.focus();
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        const guess = guessArray.join('');
        if (!guess || submitting) return;

        setSubmitting(true);
        try {
            const res = await submitGuess(puzzle.id, guess);
            setResult(res.data);
            if (res.data.correct) {
                setScore(prev => prev + res.data.scoreDelta);
            } else {
                setShake(true);
                setTimeout(() => setShake(false), 600);
            }
        } catch (err) {
            setResult({ error: 'Failed to submit guess.' });
        } finally {
            setSubmitting(false);
        }
    };

    const handleNext = () => {
        if (result?.nextAvailable) {
            fetchPuzzle();
        } else {
            setCompleted(true);
        }
    };

    const handleRestart = async () => {
        try {
            setLoading(true);
            await restartPack(packId);
            setCompleted(false);
            setScore(0);
            fetchPuzzle();
        } catch (err) {
            const msg = err.response?.data?.message || 'Failed to restart pack.';
            alert(msg);
            setLoading(false);
        }
    };

    if (loading) return (
        <div className="loading-screen">
            <div className="spinner"></div>
            <p>Loading puzzle...</p>
        </div>
    );

    if (completed) return (
        <div className="page-container">
            <div className="completion-screen">
                <h1>Pack Completed!</h1>
                <p className="completion-pack">{pack?.name}</p>
                <div className="completion-score">
                    <span className="score-label">Session Score</span>
                    <span className="score-value">{score}</span>
                </div>
                <div className="completion-actions">
                    <button onClick={handleRestart} className="btn btn-primary">
                        Restart Pack
                    </button>
                    <button onClick={() => navigate('/packs')} className="btn btn-outline">
                        Choose Another Pack
                    </button>
                </div>
            </div>
        </div>
    );

    return (
        <div className="page-container">
            <div className="play-header">
                <button onClick={() => navigate('/packs')} className="btn btn-ghost btn-sm">
                    ← Back to Packs
                </button>
                <h2>{pack?.name}</h2>
                <div className="play-score">Score: <strong>{score}</strong></div>
            </div>

            <div className="play-area">
                <div className="images-grid">
                    {puzzle?.imageUrls?.map((url, idx) => (
                        <div key={idx} className="puzzle-image-wrapper">
                                <img
                                    src={url.startsWith('http') ? url : `${RESOURCE_API}${url}`}
                                    alt={`Clue ${idx + 1}`}
                                    className="puzzle-image"
                                    loading="eager"
                                />
                            <span className="image-number">{idx + 1}</span>
                        </div>
                    ))}
                </div>

                {puzzle?.hint && (
                    <div className="hint-bar">
                        <span className="hint-text">Hint: {puzzle.hint}</span>
                    </div>
                )}

                <form onSubmit={handleSubmit} className={`guess-form ${shake ? 'shake' : ''}`}>
                    <div className="guess-input-wrapper">
                        <div className="letter-inputs-container">
                            {guessArray.map((char, idx) => (
                                <input
                                    key={idx}
                                    ref={el => inputRefs.current[idx] = el}
                                    type="text"
                                    value={char}
                                    readOnly
                                    onClick={() => handleInputClick(idx)}
                                    className={`letter-input ${char ? 'has-value' : ''} ${result ? (result.correct ? 'correct' : 'wrong') : ''}`}
                                    autoComplete="off"
                                    maxLength={1}
                                    disabled={submitting || !!result}
                                />
                            ))}
                        </div>

                        {!result && (
                            <div className="shuffled-letters-grid">
                                {shuffledLetters.map((l) => (
                                    <button
                                        key={l.id}
                                        type="button"
                                        className={`shuffled-letter-btn ${l.isUsed ? 'used' : ''}`}
                                        onClick={() => handleLetterClick(l)}
                                        disabled={l.isUsed || submitting}
                                    >
                                        {l.char}
                                    </button>
                                ))}
                            </div>
                        )}

                        {!result && (
                            <div className="submit-container">
                                <button type="submit" className="btn btn-primary guess-btn" disabled={submitting || guessArray.some(c => !c)}>
                                    {submitting ? <span className="spinner-sm"></span> : 'Submit'}
                                </button>
                            </div>
                        )}
                    </div>

                    {result && (
                        <div className={`result-feedback ${result.correct ? 'result-correct' : 'result-wrong'}`}>
                            <div className="result-message">
                                {result.correct
                                    ? <><h3>Correct!</h3><p>+{result.scoreDelta} points</p></>
                                    : <><h3>Wrong!</h3><p>Try the next puzzle</p></>
                                }
                            </div>
                            <button type="button" onClick={handleNext} className="btn btn-primary">
                                {result.nextAvailable ? 'Next Puzzle' : 'View Results'}
                            </button>
                        </div>
                    )}
                    <div className="difficulty-indicator">
                        Difficulty: {puzzle?.difficulty || 1}/5
                    </div>
                </form>
            </div>
        </div>
    );
}
