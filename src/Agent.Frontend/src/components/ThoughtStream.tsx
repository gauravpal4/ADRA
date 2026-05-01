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

const getAgentIcon = (agentName: string) => {
  switch (agentName?.toLowerCase()) {
    case 'dba':
      return <Activity className="w-5 h-5" />;
    case 'safety':
      return <CheckCircle className="w-5 h-5" />;
    case 'orchestrator':
      return <Brain className="w-5 h-5" />;
    default:
      return <Eye className="w-5 h-5" />;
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

// Agent Quadrant Component
const AgentQuadrant = ({ 
  agentName, 
  thoughts, 
  color 
}: { 
  agentName: string; 
  thoughts: AgentThought[]; 
  color: string;
}) => {
  const agentThoughts = thoughts.filter(t => t.agentName.toLowerCase() === agentName.toLowerCase());
  const latestThoughts = agentThoughts.slice(-5).reverse(); // Show last 5 thoughts

  return (
    <div className="h-full flex flex-col border rounded-lg" style={{
      borderColor: `var(--window-border)`,
      background: 'var(--thought-bg)'
    }}>
      {/* Quadrant Header */}
      <div className={`p-3 border-b flex items-center gap-2 ${color}`} style={{
        borderColor: `var(--window-border)`
      }}>
        {getAgentIcon(agentName)}
        <span className="font-bold text-sm">{agentName}</span>
        <span className="ml-auto text-xs theme-text-tertiary bg-slate-700/30 px-2 py-0.5 rounded">
          {agentThoughts.length}
        </span>
      </div>

      {/* Quadrant Content */}
      <div className="flex-1 overflow-auto p-2 space-y-2">
        {latestThoughts.length === 0 ? (
          <div className="flex items-center justify-center h-full">
            <div className="text-center text-xs theme-text-tertiary">
              <div className="mb-2 opacity-30">
                {getAgentIcon(agentName)}
              </div>
              <p>No thoughts yet</p>
            </div>
          </div>
        ) : (
          latestThoughts.map((thought, index) => (
            <div
              key={thought.id}
              className="p-2 rounded border-l-2 bg-slate-800/20 hover:bg-slate-800/40 transition-all"
              style={{ 
                borderLeftColor: thought.agentName.toLowerCase() === 'dba' ? '#3b82f6' :
                                 thought.agentName.toLowerCase() === 'safety' ? '#a78bfa' :
                                 thought.agentName.toLowerCase() === 'orchestrator' ? '#10b981' : '#64748b',
                animationDelay: `${index * 0.05}s`
              }}
            >
              <div className="flex items-center gap-2 mb-1">
                {getEmoji(thought.thoughtType)}
                <span className="text-xs theme-text-secondary">
                  {thought.thoughtType}
                </span>
                {thought.proposalId && (
                  <span className="text-xs px-1.5 py-0.5 rounded bg-blue-500/20 text-blue-400 border border-blue-500/30">
                    #{thought.proposalId}
                  </span>
                )}
                <span className="ml-auto text-xs theme-text-tertiary">
                  {formatTimestamp(thought.timestamp).split(':').slice(0, 2).join(':')}
                </span>
              </div>
              <div className="text-xs theme-text-primary leading-relaxed line-clamp-3">
                {thought.content}
              </div>
            </div>
          ))
        )}
      </div>
    </div>
  );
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

      <div className="terminal-content flex-1 overflow-hidden p-2">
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
          /* 2x2 Grid Layout for Agents */
          <div className="grid grid-cols-2 gap-3 h-full">
            {/* Top Left - DBA Agent */}
            <AgentQuadrant 
              agentName="DBA" 
              thoughts={thoughts} 
              color="text-blue-400"
            />

            {/* Top Right - Safety Agent */}
            <AgentQuadrant 
              agentName="Safety" 
              thoughts={thoughts} 
              color="text-purple-400"
            />

            {/* Bottom Left - Orchestrator */}
            <AgentQuadrant 
              agentName="Orchestrator" 
              thoughts={thoughts} 
              color="text-green-400"
            />

            {/* Bottom Right - Other/Unknown Agents */}
            <AgentQuadrant 
              agentName="Other" 
              thoughts={thoughts.filter(t => 
                !['dba', 'safety', 'orchestrator'].includes(t.agentName.toLowerCase())
              )} 
              color="text-slate-400"
            />
          </div>
        )}
      </div>
    </div>
  );
};
