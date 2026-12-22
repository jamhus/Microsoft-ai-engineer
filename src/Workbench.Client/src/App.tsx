import { Routes, Route, Navigate } from 'react-router-dom';
import AppLayout from './components/AppLayout';
import RagChatPage from './pages/RagChatPage';
import GenerativeAiPage from './pages/GenerativeAiPage';
import AiSearchPage from './pages/AiSearchPage';
import ContentPage from './pages/ContentPage';
import SpeechPage from './pages/SpeechPage';
import ImageStudioPage from './pages/ImageStudioPage';
import AiLanguagePage from './pages/AiLanguagePage';

const App = () => {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<Navigate to="/search" replace />} />
        <Route path="rag" element={<RagChatPage />} />
        <Route path="generative-ai" element={<GenerativeAiPage />} />
        <Route path="search" element={<AiSearchPage />} />
        <Route path="content" element={<ContentPage />} />
        <Route path="speech" element={<SpeechPage />} />
        <Route path="images" element={<ImageStudioPage />} />
        <Route path="language" element={<AiLanguagePage />} />
        <Route path="*" element={<Navigate to="/search" replace />} />
      </Route>
    </Routes>
  );
};

export default App;
