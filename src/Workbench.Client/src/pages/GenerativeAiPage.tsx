import { useState } from 'react';
import { readError } from '../helpers/invoiceFormat';
import type { AssistantTurn, DeveloperAssistantResponse } from '../models/generativeAiTypes';
import AssistantChat from './generativeAiPageItems/AssistantChat';
import ToolExecutionLog from './generativeAiPageItems/ToolExecutionLog';

const GenerativeAiPage = () => {
  const [turns, setTurns] = useState<AssistantTurn[]>([]);
  const [latest, setLatest] = useState<DeveloperAssistantResponse | null>(null);
  const [conversationId, setConversationId] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const startNew = () => {
    setTurns([]);
    setLatest(null);
    setConversationId(null);
  };

  const ask = async (question: string) => {
    setTurns((t) => [...t, { role: 'user', text: question }]);
    setLatest(null);
    setLoading(true);
    try {
      const res = await fetch('/api/generative-ai/developer-assistant', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ question, conversationId }),
      });
      if (!res.ok) throw new Error(await readError(res));
      const response: DeveloperAssistantResponse = await res.json();
      setTurns((t) => [...t, { role: 'assistant', response }]);
      setLatest(response);
      setConversationId(response.conversationId);
    } catch (e) {
      const text = e instanceof Error ? e.message : 'Det gick inte att få ett svar.';
      setTurns((t) => [...t, { role: 'error', text }]);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="d-flex flex-column" style={{ height: 'calc(100vh - 3rem)' }}>
      <div className="d-flex align-items-center gap-2 mb-1">
        <h1 className="h4 mb-0">Developer Assistant</h1>
        <span className="badge text-bg-warning">Demodata</span>
        {latest?.agentVersion && (
          <span className="badge text-bg-secondary">Agent version {latest.agentVersion}</span>
        )}
        <button
          type="button"
          className="btn btn-sm btn-outline-primary ms-auto"
          disabled={loading || turns.length === 0}
          onClick={startNew}
        >
          <i className="bi bi-plus-lg me-1" aria-hidden="true" />
          Nytt samtal
        </button>
      </div>
      <p className="text-secondary">
        Agenten finns i Foundry Agent Service, som också minns samtalet. Den begär verktyg, och .NET
        kör dem. Byggen, deployments och incidenter är påhittade.
      </p>

      <div className="row g-3 flex-grow-1" style={{ minHeight: 0 }}>
        <div className="col-6 h-100">
          <AssistantChat turns={turns} loading={loading} onAsk={(q) => void ask(q)} />
        </div>
        <div className="col-6 h-100">
          <ToolExecutionLog response={latest} loading={loading} />
        </div>
      </div>
    </div>
  );
};

export default GenerativeAiPage;
