import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from './contexts/AuthContext';
import { ProtectedRoute, AdminRoute } from './components/ProtectedRoute';
import Navbar from './components/Navbar';

import LoginPage from './pages/LoginPage';
import RegisterPage from './pages/RegisterPage';
import PacksPage from './pages/PacksPage';
import PlayPage from './pages/PlayPage';
import ProfilePage from './pages/ProfilePage';
import ImagesPage from './pages/admin/ImagesPage';
import TagsPage from './pages/admin/TagsPage';
import PuzzlesPage from './pages/admin/PuzzlesPage';
import AdminPacksPage from './pages/admin/AdminPacksPage';

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <div className="app">
          <Navbar />
          <main className="main-content">
            <Routes>
              {/* Public */}
              <Route path="/login" element={<LoginPage />} />
              <Route path="/register" element={<RegisterPage />} />

              {/* Player (protected) */}
              <Route path="/packs" element={<ProtectedRoute><PacksPage /></ProtectedRoute>} />
              <Route path="/play/:packId" element={<ProtectedRoute><PlayPage /></ProtectedRoute>} />
              <Route path="/profile" element={<ProtectedRoute><ProfilePage /></ProtectedRoute>} />

              {/* Admin CMS */}
              <Route path="/admin/images" element={<AdminRoute><ImagesPage /></AdminRoute>} />
              <Route path="/admin/tags" element={<AdminRoute><TagsPage /></AdminRoute>} />
              <Route path="/admin/puzzles" element={<AdminRoute><PuzzlesPage /></AdminRoute>} />
              <Route path="/admin/packs" element={<AdminRoute><AdminPacksPage /></AdminRoute>} />

              {/* Default */}
              <Route path="*" element={<Navigate to="/packs" replace />} />
            </Routes>
          </main>
        </div>
      </AuthProvider>
    </BrowserRouter>
  );
}
