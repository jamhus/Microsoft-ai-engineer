import { useState } from 'react';
import { readError } from '../helpers/invoiceFormat';
import type { AssistantTurn, DeveloperAssistantResponse } from '../models/generativeAiTypes';
import AssistantChat from './generativeAiPageItems/AssistantChat';
import ToolExecutionLog from './generativeAiPageItems/ToolExecutionLog';

const GenerativeAiPage = () => {
  const [turns, setTurns] = useState<AssistantTurn[]>([]);
  const [latest, setLatest] = useState<DeveloperAssistantResponse | null>(null);
  const [loading, setLoading] = useState(false);

  const ask = async (question: string) => {
    setTurns((t) => [...t, { role: 'user', text: question }]);
    setLatest(null);
    setLoading(true);
    try {
      const res = await fetch('/api/generative-ai/developer-assistant', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ question }),
      });
      if (!res.ok) throw new Error(await readError(res));
      const response: DeveloperAssistantResponse = await res.json();
      setTurns((t) => [...t, { role: 'assistant', response }]);
      setLatest(response);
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
      </div>
      <p className="text-secondary">
        Modellen begär verktygsanrop, .NET styr när och hur de utförs. Byggen, deployments och
        incidenter är påhittade, och varje fråga besvaras för sig.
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
