import type { DeveloperAssistantResponse, ToolExecution } from '../../models/generativeAiTypes';

interface ToolExecutionLogProps {
  response: DeveloperAssistantResponse | null;
  loading: boolean;
}

/** What the model requested and what .NET did, in order, for the latest answer. */
const ToolExecutionLog = ({ response, loading }: ToolExecutionLogProps) => (
  <div className="card h-100 overflow-hidden">
    <div className="card-header fw-semibold">
      <i className="bi bi-list-check me-2" aria-hidden="true" />
      Tool Execution Log
    </div>

    <div className="card-body overflow-auto d-flex flex-column gap-2">
      {!response && (
        <p className="text-secondary mb-0">
          {loading
            ? 'Loggen visas när svaret är klart.'
            : 'Här visas vilka verktyg modellen begär och vad .NET faktiskt kör.'}
        </p>
      )}

      {response?.toolExecutions.map((tool, i) => <LogEntry key={i} order={i + 1} tool={tool} />)}

      {response && (
        <div className="border rounded px-3 py-2">
          <i className="bi bi-stars text-info me-2" aria-hidden="true" />
          <span className="fw-semibold">Modellen skrev svaret</span>
          {response.toolExecutions.length === 0 && (
            <p className="text-secondary small mb-0 mt-1">Inga verktyg begärdes.</p>
          )}
        </div>
      )}
    </div>
  </div>
);

export default ToolExecutionLog;

const LogEntry = ({ order, tool }: { order: number; tool: ToolExecution }) => (
  <div className="border rounded px-3 py-2 small">
    <div className="d-flex align-items-baseline gap-2">
      <span className="badge text-bg-secondary">{order}</span>
      <div className="flex-grow-1">
        <i className="bi bi-stars text-info me-1" aria-hidden="true" />
        <span className="fw-semibold">Modellen begärde</span>
        <div>
          <code className="text-break">
            {tool.name}({tool.arguments === '{}' ? '' : tool.arguments})
          </code>
        </div>
        <div className="mt-1">
          <i className="bi bi-cpu me-1" aria-hidden="true" />
          <span className="fw-semibold">.NET</span>
          <span className={`badge ms-2 ${tool.executed ? 'text-bg-success' : 'text-bg-danger'}`}>
            {tool.executed ? 'Kördes' : 'Nekades'}
          </span>
        </div>
        <code className="text-break text-body-secondary">{tool.result}</code>
      </div>
    </div>
  </div>
);
