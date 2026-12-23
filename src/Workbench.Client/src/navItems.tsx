export interface NavItem {
  path: string;
  label: string;
  /** Bootstrap Icons class, e.g. "bi-chat-dots". */
  icon: string;
}

/**
 * Exactly eight navigation entries, in the fixed baseline order
 * (ADR 002). The router and the sidebar both consume this list.
 */
export const navItems: NavItem[] = [
  { path: '/search', label: 'AI Search', icon: 'bi-search' },
  { path: '/rag', label: 'RAG', icon: 'bi-chat-dots' },
  { path: '/agent-service', label: 'Agent Service', icon: 'bi-robot' },
  { path: '/agentic-workflow', label: 'Agentic Workflow', icon: 'bi-diagram-3' },
  { path: '/content', label: 'Content', icon: 'bi-file-earmark-text' },
  { path: '/language', label: 'AI Language', icon: 'bi-translate' },
  { path: '/speech', label: 'Speech', icon: 'bi-mic' },
  { path: '/images', label: 'Image Studio', icon: 'bi-image' },
];
