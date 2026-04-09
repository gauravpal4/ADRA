import { Activity, Brain, CheckCircle, Eye, Sparkles } from 'lucide-react';
import type { AgentThought } from '../hooks/useSignalR';

interface ThoughtStreamProps {
  thoughts: AgentThought[];
}

const getEmoji = (thoughtType: string) => {
  const iconClass = "w-4 h-4";
  switch (thoughtType?.toLowerCase()) {
    case 'observation':
      return <Eye className={`${iconClass} text-cyan-400`} />;
    case 'thought':
      return <Brain className={`${iconClass} text-purple-400`} />;
    case 'action':
      return <Activity className={`${iconClass} text-blue-400`} />;
    case 'validation':
      return <CheckCircle className={`${iconClass} text-green-400`} />;
    default:
      return <Sparkles className={`${iconClass} text-slate-400`} />;
  }
};

const getAgentColor = (agentName: string) => {
  switch (agentName?.toLowerCase()) {
    case 'dba':
      return 'border-blue-500 bg-blue-500/5';
    case 'safety':
      return 'border-purple-500 bg-purple-500/5';
    case 'orchestrator':
      return 'border-green-500 bg-green-500/5';
    default:
      return 'border-slate-600 bg-slate-700/20';
  }
};

const getAgentNameColor = (agentName: string) => {
  switch (agentName?.toLowerCase()) {
    case 'dba':
      return 'text-blue-400';
    case 'safety':
      return 'text-purple-400';
    case 'orchestrator':
      return 'text-green-400';
    default:
      return 'text-slate-400';
  }
};

const formatTimestamp = (timestamp: string) => {
  const date = new Date(timestamp);
  return date.toLocaleTimeString('en-US', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  });
};

export const ThoughtStream = ({ thoughts }: ThoughtStreamProps) => {
  return (
    <div className="terminal-window h-full flex flex-col">
      <div className="terminal-header">
        <div className="terminal-dot bg-red-500"></div>
        <div className="terminal-dot bg-yellow-400"></div>
        <div className="terminal-dot bg-green-500"></div>
        <span className="ml-2 text-sm font-semibold theme-text-primary flex items-center gap-2">
          <Brain className="w-4 h-4" />
          Agent Thought Stream
        </span>
        <span className="ml-auto text-xs theme-text-tertiary px-2 py-1 rounded" style={{backgroundColor: 'var(--thought-bg)'}}>
          {thoughts.length} {thoughts.length === 1 ? 'thought' : 'thoughts'}
        </span>
      </div>

      <div className="terminal-content flex-1 overflow-auto">
        {thoughts.length === 0 ? (
          <div className="flex items-center justify-center h-full theme-text-tertiary">
            <div className="text-center animate-fade-in">
              <div className="relative inline-block mb-4">
                <Brain className="w-16 h-16 mx-auto opacity-20" />
                <Sparkles className="w-6 h-6 absolute -top-2 -right-2 text-blue-400 animate-pulse" />
              </div>
              <p className="text-lg font-semibold theme-text-secondary">Waiting for agent thoughts...</p>
              <p className="text-sm mt-2 theme-text-tertiary">Agents will stream their reasoning here in real-time</p>
              <div className="mt-6 flex items-center justify-center gap-4 text-xs">
                <div className="flex items-center gap-2">
                  <div className="w-2 h-2 rounded-full bg-blue-500"></div>
                  <span className="theme-text-tertiary">DBA</span>
                </div>
                <div className="flex items-center gap-2">
                  <div className="w-2 h-2 rounded-full bg-purple-500"></div>
                  <span className="theme-text-tertiary">Safety</span>
                </div>
                <div className="flex items-center gap-2">
                  <div className="w-2 h-2 rounded-full bg-green-500"></div>
                  <span className="theme-text-tertiary">Orchestrator</span>
                </div>
              </div>
            </div>
          </div>
        ) : (
          <div className="space-y-3">
            {thoughts.map((thought, index) => (
              <div
                key={thought.id}
                className={`thought-item ${getAgentColor(thought.agentName)}`}
                style={{ animationDelay: `${index * 0.05}s` }}
              >
                <div className="flex items-center gap-2 mb-2 flex-wrap">
                  <div className="flex items-center gap-2">
                    {getEmoji(thought.thoughtType)}
                    <span className={`font-bold text-sm ${getAgentNameColor(thought.agentName)}`}>
                      {thought.agentName}
                    </span>
                  </div>
                  <span className="text-xs px-2 py-0.5 rounded theme-text-secondary border" style={{backgroundColor: 'var(--thought-bg)', borderColor: 'var(--window-border)'}}>
                    {thought.thoughtType}
                  </span>
                  {thought.proposalId && (
                    <span className="text-xs px-2 py-0.5 rounded bg-blue-500/20 text-blue-400 border border-blue-500/30">
                      Proposal #{thought.proposalId}
                    </span>
                  )}
                  <span className="ml-auto text-xs theme-text-tertiary">
                    {formatTimestamp(thought.timestamp)}
                  </span>
                </div>
                <div className="text-sm theme-text-primary pl-6 leading-relaxed">
                  {thought.content}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
};
