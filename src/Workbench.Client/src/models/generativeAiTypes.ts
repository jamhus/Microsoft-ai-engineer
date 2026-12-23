// Mirrors Workbench.Contracts/GenerativeAi (camelCase JSON).

export interface ToolExecution {
  name: string;
  /** The arguments exactly as the model wrote them (JSON). */
  arguments: string;
  /** False if the model asked for a tool that does not exist. */
  executed: boolean;
  /** What .NET sent back to the model. */
  result: string;
}

export interface AgentInfo {
  name: string;
  version: string;
}

export interface DeveloperAssistantResponse {
  answer: string;
  toolExecutions: ToolExecution[];
  /** Sent with the next question. Null if the conversation cannot be continued. */
  conversationId: string | null;
  agentVersion: string | null;
}

export type AssistantTurn =
  | { role: 'user'; text: string }
  | { role: 'assistant'; response: DeveloperAssistantResponse }
  | { role: 'error'; text: string };
