import type { AgentThought } from '../hooks/useSignalR';
import { Activity, Brain, CheckCircle, Eye } from 'lucide-react';

interface ThoughtStreamProps {
  thoughts: AgentThought[];
}

const getEmoji = (thoughtType: string) => {
  switch (thoughtType?.toLowerCase()) {
    case 'observation':
      return <Eye className="w-4 h-4" />;
    case 'thought':
      return <Brain className="w-4 h-4" />;
    case 'action':
      return <Activity className="w-4 h-4" />;
    case 'validation':
      return <CheckCircle className="w-4 h-4" />;
    default:
      return <Brain className="w-4 h-4" />;
  }
};

const getAgentColor = (agentName: string) => {
  switch (agentName?.toLowerCase()) {
    case 'dba':
      return 'border-agent-dba text-agent-dba';
    case 'safety':
      return 'border-agent-safety text-agent-safety';
    case 'orchestrator':
      return 'border-agent-orchestrator text-agent-orchestrator';
    default:
      return 'border-gray-600 text-gray-400';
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
        <div className="terminal-dot bg-yellow-500"></div>
        <div className="terminal-dot bg-green-500"></div>
        <span className="ml-2 text-sm text-gray-400">Agent Thought Stream</span>
        <span className="ml-auto text-xs text-gray-500">
          {thoughts.length} thoughts
        </span>
      </div>

      <div className="terminal-content flex-1 overflow-auto">
        {thoughts.length === 0 ? (
          <div className="flex items-center justify-center h-full text-gray-500">
            <div className="text-center">
              <Brain className="w-12 h-12 mx-auto mb-2 opacity-50" />
              <p>Waiting for agent thoughts...</p>
              <p className="text-xs mt-2">Agents will stream their reasoning here in real-time</p>
            </div>
          </div>
        ) : (
          <div className="space-y-2">
            {thoughts.map((thought) => (
              <div
                key={thought.id}
                className={`thought-item ${getAgentColor(thought.agentName)}`}
              >
                <div className="flex items-center gap-2 mb-1">
                  {getEmoji(thought.thoughtType)}
                  <span className="font-bold">{thought.agentName}</span>
                  <span className="text-xs text-gray-500">
                    {thought.thoughtType}
                  </span>
                  {thought.proposalId && (
                    <span className="text-xs bg-gray-700 px-2 py-0.5 rounded">
                      Proposal #{thought.proposalId}
                    </span>
                  )}
                  <span className="ml-auto text-xs text-gray-500">
                    {formatTimestamp(thought.timestamp)}
                  </span>
                </div>
                <div className="text-sm text-gray-300 pl-6">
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
