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

export interface DeveloperAssistantResponse {
  answer: string;
  toolExecutions: ToolExecution[];
}

export type AssistantTurn =
  | { role: 'user'; text: string }
  | { role: 'assistant'; response: DeveloperAssistantResponse }
  | { role: 'error'; text: string };
